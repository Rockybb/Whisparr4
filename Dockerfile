# Runtime image for a self-hosted build of this Whisparr fork.
#
# This expects the linux-x64 package to already be built in the build context at
#   _artifacts/linux-x64/net10.0/Whisparr
# which is produced by:
#   ./build.sh --backend --frontend --packages -f net10.0 -r linux-x64
#
# The build uses SelfContained=True, so the published app bundles the .NET
# runtime and only OS-level native dependencies are needed here.

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0

# Native dependencies Whisparr needs at runtime
RUN apt-get update \
 && apt-get install -y --no-install-recommends \
      sqlite3 \
      mediainfo \
      xmlstarlet \
      ca-certificates \
      tzdata \
 && rm -rf /var/lib/apt/lists/*

# App binaries (self-contained linux-x64 build)
COPY _artifacts/linux-x64/net10.0/Whisparr /app
RUN chmod +x /app/Whisparr

ENV XDG_CONFIG_HOME=/config \
    TZ=Etc/UTC \
    DOTNET_EnableDiagnostics=0

# Config lives here so it survives container recreation. On Unraid, map this to
# /mnt/user/appdata/whisparr4 and run the container as --user 99:100.
VOLUME ["/config"]
EXPOSE 6969

ENTRYPOINT ["/app/Whisparr", "-nobrowser", "-data=/config"]
