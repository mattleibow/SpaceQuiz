# SpaceQuiz

A 10-question space exploration quiz built with .NET 11 Blazor WebAssembly. Each game has one 50/50 and one Ask an Astronaut lifeline; results track their use without changing the score.

## Build and run

Install the .NET 11 SDK, then run:

```sh
dotnet build SpaceQuiz.csproj
dotnet run --project SpaceQuiz.csproj
```

## GitHub Pages

Pull requests targeting `main` run the same build to verify it, without uploading or
deploying. The Pages workflow deploys only on pushes to the default branch,
currently `main`. It runs:

```sh
dotnet publish SpaceQuiz.csproj -c Release -o publish -p:WasmBuildNative=false
```

Only `publish/wwwroot` is uploaded, including `_framework`. The workflow changes
the published `index.html` base href to `/SpaceQuiz/` for
<https://mattleibow.github.io/SpaceQuiz/>. The source base href remains `/` for
local development, and asset URLs remain relative. Publish output is ignored by
Git; native WASM building and AOT are not added.

Before the first deployment, a repository administrator must select **GitHub
Actions** under **Settings > Pages > Build and deployment > Source**. Actions
must be enabled and allowed to use `actions/checkout`, `actions/setup-dotnet`,
`actions/upload-pages-artifact`, and `actions/deploy-pages`. The build job needs
only `contents: read`; the deployment job needs `pages: write` and
`id-token: write`. Allow only `main` to deploy to the `github-pages` environment;
if required reviewers are configured, they must approve each deployment.

The repository name determines the case-sensitive project Pages path:
`SpaceQuiz` uses `/SpaceQuiz/`, not `/space-quiz/`. If the repository name, default
branch, or Pages URL changes, update the workflow and this documentation.
