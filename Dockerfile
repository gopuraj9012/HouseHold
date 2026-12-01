# Builds the Angular client and the ASP.NET Core server into one image.
# The server serves the API under /api and the Angular app from wwwroot.

ARG NODE_IMAGE=node:22-alpine
FROM ${NODE_IMAGE} AS client
WORKDIR /src/household.client
COPY household.client/package*.json household.client/.npmrc ./
RUN npm ci
COPY household.client/ ./
RUN npx ng build --configuration production

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS server
WORKDIR /src
COPY HouseHold.Domain/*.csproj HouseHold.Domain/
COPY HouseHold.Application/*.csproj HouseHold.Application/
COPY HouseHold.Infrastructure/*.csproj HouseHold.Infrastructure/
COPY HouseHold.Server/*.csproj HouseHold.Server/
RUN dotnet restore HouseHold.Server/HouseHold.Server.csproj
COPY HouseHold.Domain/ HouseHold.Domain/
COPY HouseHold.Application/ HouseHold.Application/
COPY HouseHold.Infrastructure/ HouseHold.Infrastructure/
COPY HouseHold.Server/ HouseHold.Server/
RUN dotnet publish HouseHold.Server/HouseHold.Server.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=server /app ./
COPY --from=client /src/household.client/dist/household.client/browser ./wwwroot
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "HouseHold.Server.dll"]
