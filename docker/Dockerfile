FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS toolchain

ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    GODOT_BIN=/opt/godot/Godot_v4.7.2-stable_mono_linux.x86_64

RUN apt-get update \
    && apt-get install -y --no-install-recommends ca-certificates curl git unzip fonts-dejavu-core libfontconfig1 \
    && rm -rf /var/lib/apt/lists/*

RUN curl -fsSL --retry 3 -o /tmp/godot.zip \
        https://github.com/godotengine/godot-builds/releases/download/4.7.2-stable/Godot_v4.7.2-stable_mono_linux_x86_64.zip \
    && echo "129f82db7bafd54ae14bb5bb284041c73860e8c7a009a3a026ca5e946cbff247  /tmp/godot.zip" | sha256sum -c - \
    && unzip -q /tmp/godot.zip -d /tmp/godot-release \
    && mv /tmp/godot-release/Godot_v4.7.2-stable_mono_linux_x86_64 /opt/godot \
    && rm /tmp/godot.zip \
    && "$GODOT_BIN" --version

FROM toolchain AS dependencies
ENV NUGET_PACKAGES=/packages
WORKDIR /restore
COPY GdTesting.sln GdTesting.csproj ./
COPY simulation/GdTesting.Simulation/*.csproj simulation/GdTesting.Simulation/
COPY tests/GdTesting.Simulation.Tests/*.csproj tests/GdTesting.Simulation.Tests/
RUN dotnet restore GdTesting.sln

FROM toolchain
ENV NUGET_PACKAGES=/opt/nuget-packages
COPY --from=dependencies --chown=app:app /packages/ /opt/nuget-packages/
COPY docker/run-tests.sh /usr/local/bin/run-tests
USER app
WORKDIR /tmp
ENTRYPOINT ["/usr/local/bin/run-tests"]
CMD ["https://github.com/malkaviano/test.git"]
