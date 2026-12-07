FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["CoffeeShop.REST/CoffeeShop.REST.csproj", "CoffeeShop.REST/"]
COPY ["CoffeeShop.Infrastructure/CoffeeShop.Infrastructure.csproj", "CoffeeShop.Infrastructure/"]
COPY ["CoffeeShop.Common/CoffeeShop.Common.csproj", "CoffeeShop.Common/"]
RUN dotnet restore "CoffeeShop.REST/CoffeeShop.REST.csproj"

COPY . .
WORKDIR "/src/CoffeeShop.REST"
RUN dotnet publish "CoffeeShop.REST.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CoffeeShop.REST.dll"]
