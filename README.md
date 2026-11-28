# RepoSentry

[![CI](https://github.com/oguzpaksoy/RepoSentry/actions/workflows/ci.yml/badge.svg)](https://github.com/oguzpaksoy/RepoSentry/actions/workflows/ci.yml)

**RepoSentry** is a small .NET CLI that gives reviewers a repeatable first-pass report for a repository. It checks common project hygiene and supports repository-specific policies for required files and forbidden paths.

## Quick start

```sh
dotnet run --project RepoSentry.csproj -- inspect .
dotnet run --project RepoSentry.csproj -- validate . --strict --json
```

`validate` exits non-zero when a policy check fails. With `--strict`, warnings also fail validation. Add `--run-checks` to run supported native commands (`dotnet test`, `go test ./...`, or `npm test`). Each command has a three-minute timeout. The tool never installs packages and never modifies the inspected repository.

## Repository policy

Create a `.reposentry.json` at the repository root:

```json
{
  "requiredFiles": ["README.md", "LICENSE", "src/app.cs"],
  "forbiddenPaths": [".env", ".env.*", "*.pem", "secrets/**"]
}
```

Required paths are exact repository-relative file paths. Forbidden paths support `*` within a path segment and `**` for zero or more directory segments. Policy paths must be relative and cannot contain `.` or `..` segments. Invalid policy JSON and unsafe paths fail validation.

The checked-in policy validates RepoSentry's own essential files and flags common local secret files. It checks path names only; it does not inspect file contents.

## Tests

```sh
dotnet test tests/RepoSentry.Tests/RepoSentry.Tests.csproj
```

The suite covers required-file checks, `*` and `**` forbidden-path matching, unsafe relative paths, malformed JSON, and the optional-policy behavior.

## Exit codes

- `0`: inspection completed; validation passed under the selected mode
- `1`: validation found a failed check, or a warning with `--strict`
- `2`: invalid command, arguments, or repository path

## Design notes

- Uses only the .NET 8 base class library; no NuGet dependencies in the CLI
- Emits readable terminal output or machine-readable JSON
- Skips common generated directories and symbolic links; caps traversal at 10,000 files
- Supports JSON policy rules for repository-specific validation
- Native checks are opt-in because they execute repository-defined build/test behavior

## Scope and limitations

This is a first-pass repository hygiene validator, not a code-quality oracle or full security scanner. It does not evaluate model reasoning, inspect file contents for secrets, or prove that code is correct.

## Roadmap

- Produce GitHub Actions annotations and SARIF output
- Add deterministic checks for changed-file scope and patch size
- Extend coverage for traversal limits, JSON output, and process timeouts

## License

MIT
