FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY btapweb2.csproj ./
RUN dotnet restore ./btapweb2.csproj

COPY . ./
RUN dotnet publish ./btapweb2.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:10000
EXPOSE 10000

ENTRYPOINT ["dotnet", "btapweb2.dll"]