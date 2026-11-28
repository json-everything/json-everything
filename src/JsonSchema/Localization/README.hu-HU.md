## Összefoglalás

A _JsonSchema.Net_ teljes mértékben implementálja a [JSON Schema](https://json-schema.org/) specifikációt, amely lehetővé teszi a JSON dokumentumok deklaratív módon történő validálását és annotálását.

Támogatott specifikációk:

- Draft 6 - `http://json-schema.org/draft-06/schema#`
- Draft 7 - `http://json-schema.org/draft-07/schema#`
- Draft 2019-09 - `https://json-schema.org/draft/2019-09/schema`
- Draft 2020-12 - `https://json-schema.org/draft/2020-12/schema`

A projekt emellett tesztkörnyezetként is működik a következő verzióhoz ("draft/next") javasolt funkciók számára.

## Hivatkozások

- [Dokumentáció](https://docs.json-everything.net/schema/basics/)
- [API-referencia](https://docs.json-everything.net/api/JsonSchema.Net/JsonSchema/)
- [Verzióinformációk](https://docs.json-everything.net/rn-json-schema/)

## Használati útmutató

A lokalizáció globális beállítása:

```c#
ErrorMessages.Culture = CultureInfo.GetCultureInfo("hu-HU");
```

vagy a lokalizáció beállítása az adott művelethez:

```c#
var options = new EvaluationOptions
{
    Culture = CultureInfo.GetCultureInfo("hu-HU")
}
```
