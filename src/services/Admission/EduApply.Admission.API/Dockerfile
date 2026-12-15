FROM mcr.microsoft.com/dotnet/sdk:10.0.405-noble@sha256:8e275ae10c1e25bad09a33afd15ae38a96fb8c7b7183b3a158a35d58e4dd46da AS build
WORKDIR /source
COPY Directory.Build.props global.json ./
COPY src ./src
RUN dotnet restore src/services/Admission/EduApply.Admission.API/EduApply.Admission.API.csproj
RUN dotnet publish src/services/Admission/EduApply.Admission.API/EduApply.Admission.API.csproj -c Release -o /publish --no-restore -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble@sha256:70aed2775011f119f2f2cca25a498b252db7bd67e6a683fd2b76ac729c21e784 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /publish .
RUN mkdir -p /var/lib/eduapply/documents && chown "$APP_UID:$APP_UID" /var/lib/eduapply/documents
USER $APP_UID
EXPOSE 8080 8443
HEALTHCHECK --interval=15s --timeout=6s --start-period=30s --retries=5 CMD ["dotnet", "EduApply.Admission.API.dll", "--health-check"]
ENTRYPOINT ["dotnet", "EduApply.Admission.API.dll"]
