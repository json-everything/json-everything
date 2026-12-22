using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using Humanizer;
using Json.More;
#pragma warning disable IL2075

namespace Json.Schema.Generation;

/// <summary>
/// Provides informative methods for types.
/// </summary>
public static class TypeExtensions
{
	/// <summary>
	/// Determines whether the type is a simple, one-dimensional, non-keyed collection.
	/// </summary>
	/// <param name="type">The type.</param>
	/// <returns>true if the type represents an array; false otherwise.</returns>
	public static bool IsArray(this Type type)
	{
		return type != typeof(string) &&
		       (type.IsArray ||
		        type == typeof(Array) ||
		        typeof(IEnumerable).IsAssignableFrom(type));
	}

	internal static Type GetMemberType(this MemberInfo info) =>
		info switch
		{
			FieldInfo fieldInfo => fieldInfo.FieldType,
			PropertyInfo propertyInfo => propertyInfo.PropertyType,
			_ => throw new NotSupportedException($"Cannot get type of {info.GetType()}")
		};

	internal static bool IsReadOnly(this MemberInfo info) =>
		info switch
		{
			FieldInfo fieldInfo => fieldInfo.IsInitOnly,
			PropertyInfo propertyInfo => !propertyInfo.CanWrite,
			_ => throw new NotSupportedException($"Cannot get readability of {info.GetType()}")
		};

	internal static bool IsWriteOnly(this MemberInfo info) =>
		info switch
		{
			FieldInfo => false,
			PropertyInfo propertyInfo => !propertyInfo.CanRead,
			_ => throw new NotSupportedException($"Cannot get writability of {info.GetType()}")
		};

	// ReSharper disable once IdentifierTypo
	private static readonly Dictionary<Type, string> _keywordedTypes =
		new()
		{
			[typeof(void)] = "void",
			[typeof(string)] = "string",
			[typeof(int)] = "int",
			[typeof(short)] = "short",
			[typeof(long)] = "long",
			[typeof(ulong)] = "ulong",
			[typeof(uint)] = "uint",
			[typeof(ushort)] = "ushort",
			[typeof(double)] = "double",
			[typeof(float)] = "float",
			[typeof(byte)] = "byte",
			[typeof(char)] = "char",
			[typeof(bool)] = "bool",
		};

	internal static bool IsJsonType(this Type type) =>
		_keywordedTypes.ContainsKey(type) ||
		type.IsSubclassOf(typeof(JsonNode));

	internal static string CSharpName(this Type type)
	{
		var sb = new StringBuilder();
		AppendCSharpName(type, sb);
		return sb.ToString();
	}

	private static void AppendCSharpName(Type type, StringBuilder sb)
	{
		if (_keywordedTypes.TryGetValue(type, out var keyword))
		{
			sb.Append(keyword);
			return;
		}

		if (type.IsNullableValueType())
		{
			AppendCSharpName(type.GetGenericArguments()[0], sb);
			sb.Append('?');
			return;
		}

		if (type is { IsNested: true, IsGenericParameter: false })
		{
			AppendCSharpName(type.DeclaringType!, sb);
			sb.Append('.');
		}

		var name = type.Name;
		if (!type.IsGenericType)
		{
			sb.Append(name);
			return;
		}

		sb.Append(name[..name.IndexOf('`')]);
		sb.Append('<');
		var arguments = type.GetGenericArguments();
		for (var i = 0; i < arguments.Length; i++)
		{
			if (i != 0)
				sb.Append(", ");
			AppendCSharpName(arguments[i], sb);
		}

		sb.Append('>');
	}

	/// <summary>
	/// Determines if the type is a nullable value type, i.e. <see cref="Nullable{T}"/>.
	/// </summary>
	/// <param name="type">The type</param>
	/// <returns>True if the type is <see cref="Nullable{T}"/>; false otherwise.</returns>
	public static bool IsNullableValueType(this Type type)
	{
		return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>);
	}

	/// <summary>
	/// Determines if the type is a nullable value type, i.e. <see cref="Nullable{T}"/>.
	/// </summary>
	/// <param name="type">The type</param>
	/// <returns>True if the type is <see cref="Nullable{T}"/>; false otherwise.</returns>
	public static bool IsNullableNumber(this Type type)
	{
		return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>) &&
			   type.GetGenericArguments()[0].IsNumber();
	}

	internal static string GetDefName(this Type type) =>
		SchemaGeneratorConfiguration.Current.TypeNameGenerator?.GenerateName(type) ??
		GetName(type).Camelize();

	private static string GetName(Type type)
	{
		if (type.IsInteger()) return "integer";
		if (type.IsNumber()) return "number";
		if (type == typeof(string)) return "string";
		if (type == typeof(bool)) return "boolean";
		if (type.IsArray)
		{
			var itemType = type.GetElementType();
			return $"array of {GetName(itemType!)}";
		}
		if (type.IsGenericType &&
		    typeof(IEnumerable<>).IsAssignableFrom(type.GetGenericTypeDefinition()) &&
		    type.GenericTypeArguments.Length == 1)
		{
			var itemType = type.GenericTypeArguments[0];
			return $"array of {GetName(itemType)}";
		}
		return GetFriendlyTypeName(type);
	}

	private static string GetFriendlyTypeName(Type type)
	{
		var sb = new StringBuilder();
		AppendFriendlyTypeName(type, sb);
		return sb.ToString();
	}

	private static void AppendFriendlyTypeName(Type type, StringBuilder sb)
	{
		var name = type.Name;
		if (!type.IsGenericType)
		{
			sb.Append(name);
			if (type is { IsNested: true, IsGenericParameter: false })
				sb.Append(" in ").Append(GetName(type.DeclaringType!));
			return;
		}

		sb.Append(name[..name.IndexOf('`')]);
		sb.Append(" of ");
		var arguments = type.GetGenericArguments();
		for (var i = 0; i < arguments.Length; i++)
		{
			if (i != 0)
				sb.Append(" and ");
			AppendFriendlyTypeName(arguments[i], sb);
		}

		if (type.IsNested)
			sb.Append(" in ").Append(GetName(type.DeclaringType!));
	}

	internal static bool IsMarkedAsNullable(this MemberInfo member)
	{
#if NET8_0_OR_GREATER
		var infoContext = member switch
		{
			PropertyInfo p => new NullabilityInfoContext().Create(p),
			FieldInfo f => new NullabilityInfoContext().Create(f),
			_ => null
		};

		return infoContext?.WriteState is NullabilityState.Nullable;
#else
		return false;
#endif
	}

	internal static bool CanBeReferenced(this Type type) => !type.IsJsonType() && !type.IsNullableValueType();
}