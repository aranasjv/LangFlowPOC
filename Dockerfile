FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY LangflowGitLabReviewPoC.slnx ./
COPY src/Langflow.Automation.Domain/Langflow.Automation.Domain.csproj src/Langflow.Automation.Domain/
COPY src/Langflow.Automation.Application/Langflow.Automation.Application.csproj src/Langflow.Automation.Application/
COPY src/Langflow.Automation.Infrastructure/Langflow.Automation.Infrastructure.csproj src/Langflow.Automation.Infrastructure/
COPY src/LangflowGitLabReview.Api/LangflowGitLabReview.Api.csproj src/LangflowGitLabReview.Api/

RUN dotnet restore src/LangflowGitLabReview.Api/LangflowGitLabReview.Api.csproj

COPY src ./src

RUN dotnet publish src/LangflowGitLabReview.Api/LangflowGitLabReview.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "LangflowGitLabReview.Api.dll"]
