FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build-env
WORKDIR /app

# Copy project files for caching layers
COPY LetterGenerator.Core/LetterGenerator.Core.csproj ./LetterGenerator.Core/
COPY LetterGenerator.Infrastructure/LetterGenerator.Infrastructure.csproj ./LetterGenerator.Infrastructure/
COPY LetterGenerator.Api/LetterGenerator.Api.csproj ./LetterGenerator.Api/

RUN dotnet restore

# Copy source code and publish
COPY LetterGenerator.Core/ ./LetterGenerator.Core/
COPY LetterGenerator.Infrastructure/ ./LetterGenerator.Infrastructure/
COPY LetterGenerator.Api/ ./LetterGenerator.Api/

# Build client app
WORKDIR /app/client-app
COPY client-app/package.json ./
RUN npm install
COPY client-app/ ./
RUN npm run build

# Build and publish API
WORKDIR /app/LetterGenerator.Api
RUN dotnet publish -c Release -o /app/out

# Build runtime image with pre-installed Chromium
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# Install Google Chrome stable and dependency libraries (Ubuntu 24.04 compatible, no Snap needed)
RUN apt-get update && apt-get install -y \
    wget \
    gnupg \
    libgbm-dev \
    --no-install-recommends && \
    wget -q -O - https://dl-ssl.google.com/linux/linux_signing_key.pub | gpg --dearmor -o /usr/share/keyrings/googlechrome-keyring.gpg && \
    echo "deb [arch=amd64 signed-by=/usr/share/keyrings/googlechrome-keyring.gpg] http://dl.google.com/linux/chrome/deb/ stable main" > /etc/apt/sources.list.d/google-chrome.list && \
    apt-get update && \
    apt-get install -y \
    google-chrome-stable \
    --no-install-recommends && \
    rm -rf /var/lib/apt/lists/*

# Set environment variable for PuppeteerSharp to map to configuration
ENV Puppeteer__ChromeExecutablePath=/usr/bin/google-chrome
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Copy build artifacts
COPY --from=build-env /app/out .

EXPOSE 8080
ENTRYPOINT ["dotnet", "LetterGenerator.Api.dll"]
