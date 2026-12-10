FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/DiscussionBoard/DiscussionBoard.csproj", "src/DiscussionBoard/"]
RUN dotnet restore "src/DiscussionBoard/DiscussionBoard.csproj"
COPY ["src/DiscussionBoard/", "src/DiscussionBoard/"]
WORKDIR "/src/src/DiscussionBoard"
RUN dotnet publish "DiscussionBoard.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
COPY --from=build /app/publish .
RUN mkdir -p /app/Data /app/Logs && chown -R $APP_UID:$APP_UID /app/Data /app/Logs
USER $APP_UID
ENTRYPOINT ["dotnet", "DiscussionBoard.dll"]
