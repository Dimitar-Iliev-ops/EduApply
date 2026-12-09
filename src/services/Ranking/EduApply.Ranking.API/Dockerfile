FROM mcr.microsoft.com/dotnet/sdk:10.0.405-noble AS build
WORKDIR /source
COPY Directory.Build.props global.json ./
COPY src ./src
RUN dotnet restore src/services/Ranking/EduApply.Ranking.API/EduApply.Ranking.API.csproj
RUN dotnet publish src/services/Ranking/EduApply.Ranking.API/EduApply.Ranking.API.csproj -c Release -o /publish --no-restore -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /publish .
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=15s --timeout=6s --start-period=30s --retries=5 CMD ["dotnet", "EduApply.Ranking.API.dll", "--health-check"]
ENTRYPOINT ["dotnet", "EduApply.Ranking.API.dll"]
