# Community Engagement

Questions, suggestions, corrections.  All are welcome.

Channels for community engagement (where I'll be looking) include:

- Issues
- Slack (link in the README)
- StackOverflow (tag with `json-everything`)

## Submitting Issues

Please be sure that you've read the [documentation](https://docs.json-everything.net) and that you're using the library correctly.  It sounds silly, but these kinds of issues are actually quite common.

> [!IMPORTANT]
> Use the [templates provided](https://github.com/json-everything/json-everything/tree/master/.github/ISSUE_TEMPLATE), even if submitting issues with the CLI or API.  This repo contains automation that runs based on the well-defined layout of those templates.

For bugs, please submit _minimal_ reproductions that demonstrate the problem you're reporting.  Do not send me your production code and expect me to debug it for you.  While testing can never cover every case, these libraries are very thoroughly tested using public suites supplemented by my own test cases.  As such I'm _very_ confident that the libraries adhere to their respective specifications.

## Submitting PRs

If you're unsure whether a change is wanted, please open an issue first so it can be discussed.  This is usually the case for new features, API changes, and behavior changes.  Once you've opened an issue, please wait for that discussion before submitting a PR.

If you're confident in the change, feel free to open a PR directly.  Be aware that it may be declined if it's not a direction the project wishes to take.  A PR without an issue must include the information the issue would have contained, so fill in the _Background_ section of the PR template.

> [!IMPORTANT]
> Use the [template provided](https://github.com/json-everything/json-everything/blob/master/.github/pull_request_template.md), even if submitting PRs with the CLI or API.  .Net Foundation requires that all contributors have read and follow this guide and the [Code of Conduct](https://github.com/json-everything/json-everything/blob/master/CODE_OF_CONDUCT.md).  PRs that do not follow these guidelines may be closed without merging, even if they pass the build and add genuine value.

When submitting a PR for a bug fix, please follow this multistep process:

1. Create a PR with only testing that demonstrates the bug.  A build should automatically trigger to run the test(s).  This build should fail, and a comment showing the test results should be added to the PR.
   - **IMPORTANT** If the build does not run, **stop here** until a maintainer can approve it.
2. Push the fix.  This triggers the build again.  At this point the tests should pass.

Following this procedure creates a sequence of builds which show that there was something wrong that was later fixed.

# Development

## Requirements

These libraries run tests in .Net 8, 9, and 10, so you'll need those.

All of the projects are configured to use the latest C# version.

## IDE

I use Visual Studio Community with Resharper, and I try to keep everything updated.

Jetbrains Rider (comes with the Resharper stuff built-in), VS Code with your favorite extensions, or any basic text editor and a command line would work just fine.  You do you.

## Running Tests

The tests can be run with any runner.  They do have quite a lot of output, which caused some problems with the results analyzer in the server build.

To address this, the test output has been disabled, but it can be re-enabled locally by setting the `JSON_EVERYTHING_TEST_OUTPUT` environment variable to "True".

## Code Style & Releases

Whie I do have an `.editorconfig` that most editors should respect, please feel free to add any code contributions using your own coding style.  Trying to conform to someone else's style can be a headache and confusing, and I prefer working code over pretty code.  I find it's easier for contributors if I make my own style adjustments after a contribution rather than forcing conformance to my preferences.

Deployments to Nuget and [json-everything.net](https://json-everything.net) occur automatically upon merging with `master`, so I usually create a secondary branch where I can first make any adjustments, including updating package versions and release notes.

For these reasons, you can expect your PRs to be retargeted to a branch other than `master`.

## What Needs Doing?

Anything in the [issues](https://github.com/json-everything/json-everything/issues?q=is%3Aopen+is%3Aissue+label%3A%22help+wanted%22) with a `help wanted` label is something that could benefit from a volunteer or two.

Of primary focus is translating the [resource file](https://github.com/json-everything/json-everything/blob/master/src/JsonSchema/Localization/Resources.resx) into additional languages for _JsonSchema.Net_.

Outside of this, PRs are welcome.  See [Submitting PRs](#submitting-prs) for when to open an issue first.
