FROM mcr.microsoft.com/dotnet/sdk:8.0.401 AS builder
RUN apt-get update -y \
 && apt-get dist-upgrade -y \
 && mkdir -p /app/hls \
WORKDIR /app

COPY ./SharpHLS.sln /app/
COPY ./hls/SharpHLS.API.csproj /app/SharpHLS.API/
COPY ./hls/SharpHLS.CLI.csproj /app/SharpHLS.CLI/
COPY ./hls/SharpJaad.AAC.csproj /app/SharpJaad.AAC/
COPY ./hls/SharpJaad.csproj /app/SharpJaad/
RUN dotnet restore

COPY ./ /app/
RUN dotnet build && dotnet publish ./hls/SharpHLS.API.csproj -c Release -o bin

FROM mcr.microsoft.com/dotnet/aspnet:8.0.8
WORKDIR /app
COPY --from=builder /app/bin ./
ENTRYPOINT ["dotnet", "SharpHLS.API.dll"]
