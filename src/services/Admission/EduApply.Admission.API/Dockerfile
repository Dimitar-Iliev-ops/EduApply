FROM mcr.microsoft.com/dotnet/sdk:10.0.405-noble@sha256:aff8e56307cc2389d1b07d60a2d9512402361d445be6e24630e1edf89ae50bcd AS build
WORKDIR /source
COPY Directory.Build.props global.json ./
COPY src ./src
RUN dotnet restore src/services/Admission/EduApply.Admission.API/EduApply.Admission.API.csproj
RUN dotnet publish src/services/Admission/EduApply.Admission.API/EduApply.Admission.API.csproj -c Release -o /publish --no-restore -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble@sha256:e4f02c02f087efd118ac2d279306df7ef2c686945dd9e42e53a5666564830cd7 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /publish .
RUN mkdir -p /var/lib/eduapply/documents && chown "$APP_UID:$APP_UID" /var/lib/eduapply/documents
USER $APP_UID
EXPOSE 8080 8443
HEALTHCHECK --interval=15s --timeout=6s --start-period=30s --retries=5 CMD ["dotnet", "EduApply.Admission.API.dll", "--health-check"]
ENTRYPOINT ["dotnet", "EduApply.Admission.API.dll"]
