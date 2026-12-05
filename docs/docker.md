# Running the game tests in Ubuntu

Build the test image once, then start a disposable container whenever you want to check a branch. The image contains Ubuntu 24.04, the .NET 10 SDK, the Godot 4.7.2 .NET editor for Linux x86-64, and the project's NuGet packages. Each run pulls a commit into an empty directory and builds its own assemblies, Godot imports, and test results. The host needs Git and access to a running Docker engine. [Ubuntu SDK image](https://learn.microsoft.com/en-us/dotnet/core/compatibility/containers/10.0/default-images-use-ubuntu) · [Godot release](https://github.com/godotengine/godot-builds/releases/tag/4.7.2-stable)

## Build the image

Run this from the repository root with network access.

```sh
docker build --platform linux/amd64 -f docker/Dockerfile -t gdtesting-tests:ubuntu .
```

Docker reuses the toolchain layers when project dependencies change. Run the build again from the updated checkout after changing a package, project reference, Godot version, or the runner itself. Ordinary gameplay and test edits only require a fresh container. [Dockerfile](../docker/Dockerfile)

## Run the tests

Start a fresh container to pull the project's default branch and run all tests.

```sh
docker run --rm gdtesting-tests:ubuntu
```

To select a different branch or fork, pass its URL and branch name.

```sh
docker run --rm --platform linux/amd64 gdtesting-tests:ubuntu "$(git remote get-url origin)" master
```

The container needs read access to the selected URL. It prints the commit hash, checks the release build, builds the Debug solution, imports the project headlessly, and runs both the xUnit and GdUnit4 suites. The console shows both test summaries. A failed command returns a nonzero exit status. Docker removes the container on exit, including on failure, and keeps the image for the next run. [Test runner](../docker/run-tests.sh)

Package restore uses the image's local package directory. If a pulled branch needs a new dependency, rebuild the image from that branch and run it again. Source edits made only in the host working tree enter this workflow once they are committed and available from the chosen Git source.

## Test a local commit offline

To check the current commit before pushing, or to test without giving the container remote credentials, pass a Git bundle as its source. With networking disabled, this also checks that the image contains the dependencies for that commit.

```sh
bundle_dir=$(mktemp -d)
git bundle create "$bundle_dir/source.bundle" HEAD
docker run --rm --network none --platform linux/amd64 \
  --mount "type=bind,src=$bundle_dir/source.bundle,dst=/source.bundle,readonly" \
  gdtesting-tests:ubuntu /source.bundle
```

Only the bundle is mounted. The checkout and all test output live inside the disposable container. The temporary bundle remains in `$bundle_dir` on the host.
