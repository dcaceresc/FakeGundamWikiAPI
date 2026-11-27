FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:8c6edfb26c85153f236d26efebd9ad349aec403583f343f201ee67838b23658d AS build
WORKDIR /App

# Copy everything
COPY . ./
# Restore as distinct layers
RUN dotnet restore FakeGundamWikiAPI.csproj
# Build and publish a release
RUN dotnet publish FakeGundamWikiAPI.csproj -o out

# Build runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:aac50ceef10391e78a899e3d2ccd00bbafa2dcb56ccf4586cbccf00edb84fc21
WORKDIR /App
COPY --from=build /App/out .
ENTRYPOINT ["dotnet", "FakeGundamWikiAPI.dll"]
