FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# 1. 复制项目文件以进行依赖还原 (Restore)
COPY ["SmartTravel.Api/SmartTravel.Api.csproj", "SmartTravel.Api/"]
COPY ["SmartTravel.Shared/SmartTravel.Shared.csproj", "SmartTravel.Shared/"]

# 2. 执行还原
RUN dotnet restore "SmartTravel.Api/SmartTravel.Api.csproj"

# 3. 复制剩余的所有源代码文件
COPY . .

# 4. 进入 API 项目目录并进行发布
WORKDIR "/src/SmartTravel.Api"
RUN dotnet publish "SmartTravel.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ==========================================
# 第二阶段：运行环境 (Run Stage)
# ==========================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080

# 暴露端口（供外部映射）
EXPOSE 8080

# 启动程序
ENTRYPOINT ["dotnet", "SmartTravel.Api.dll"]