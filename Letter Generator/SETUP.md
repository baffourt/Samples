# Development Setup Guide

This guide provides detailed instructions for setting up the UEAB Admission Letter Generator development environment using Docker for database services.

## Prerequisites

### Required Software
- **Docker Desktop** (latest version) - [Download here](https://www.docker.com/products/docker-desktop)
- **.NET 10.0 SDK** - [Download here](https://dotnet.microsoft.com/download/dotnet/10.0)
- **Node.js 18+** - [Download here](https://nodejs.org/)
- **Git** - [Download here](https://git-scm.com/downloads)

### Verify Installations
```bash
# Check Docker
docker --version
docker-compose --version

# Check .NET
dotnet --version

# Check Node.js
node --version
npm --version

# Check Git
git --version
```

## Initial Setup

### 1. Clone the Repository
```bash
git clone <repository-url>
cd "Letter Generator"
```

### 2. Start Docker Services
The project uses Docker Compose to run SQL Server and other services.

```bash
# Start all services in detached mode
docker-compose up -d

# Verify services are running
docker-compose ps
```

Expected output should show:
- `lettergenerator-db` - SQL Server database

### 3. Wait for SQL Server Initialization
SQL Server takes 30-60 seconds to initialize. Check logs:
```bash
docker-compose logs lettergenerator-db
```

Look for: "SQL Server is now ready for client connections"

## Database Configuration

### Connection String Settings
The docker-compose.yml configures SQL Server with:
- **Host**: localhost,1433
- **Database**: LetterGeneratorDb
- **User**: sa
- **Password**: YourStrong@Passw0rd

### Update Application Configuration
Edit `LetterGenerator.Api/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=LetterGeneratorDb;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;MultipleActiveResultSets=true"
  },
  "Cors": {
    "AllowedOrigins": [ "http://localhost:5173", "https://localhost:5173", "http://localhost:5000" ]
  }
}
```

### Development Settings
For development, also update `LetterGenerator.Api/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=LetterGeneratorDb;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;MultipleActiveResultSets=true"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.AspNetCore": "Information"
    }
  }
}
```

## Backend Setup

### 1. Restore Dependencies
```bash
dotnet restore
```

### 2. Build the Solution
```bash
dotnet build
```

### 3. Run Database Migrations
```bash
# Add initial migration (if not already done)
dotnet ef migrations add InitialCreate --project LetterGenerator.Infrastructure

# Apply migrations to database
dotnet ef database update --project LetterGenerator.Infrastructure
```

### 4. Test Database Connection
```bash
dotnet run --project LetterGenerator.Api
```

Check console output for successful database connection.

## Frontend Setup

### 1. Navigate to Client App
```bash
cd client-app
```

### 2. Install Dependencies
```bash
npm install
```

### 3. Development Mode (Optional)
For hot-reload during development:
```bash
npm run dev
```

This runs the frontend on http://localhost:5173

### 4. Production Build
For integrated deployment with the API:
```bash
npm run build
```

This creates the `dist/` folder which gets copied to the API's wwwroot.

## Running the Application

### Option 1: Development Mode (Separate Frontend & Backend)

**Terminal 1 - Backend:**
```bash
cd "Letter Generator"
dotnet run --project LetterGenerator.Api
```

**Terminal 2 - Frontend:**
```bash
cd "Letter Generator/client-app"
npm run dev
```

Access:
- Frontend: http://localhost:5173
- Backend API: http://localhost:5000
- Swagger: http://localhost:5000/swagger

### Option 2: Integrated Mode (Recommended)

The .csproj file automatically builds the React app during the API build.

```bash
cd "Letter Generator"
dotnet run --project LetterGenerator.Api
```

Access:
- Application: http://localhost:5000
- Swagger: http://localhost:5000/swagger

## Docker Container Build (Optional)

To run the entire application in Docker:

```bash
# Build the application image
docker build -t letter-generator .

# Run the container
docker run -p 8080:8080 --network letter-generator_default letter-generator
```

## Troubleshooting

### Docker Issues

**Docker Desktop not running:**
```bash
# Start Docker Desktop from Applications/Start Menu
# Verify with:
docker info
```

**Container won't start:**
```bash
# Check logs
docker-compose logs

# Recreate containers
docker-compose down
docker-compose up -d
```

**Port conflicts:**
```bash
# Check what's using port 1433
netstat -ano | findstr :1433

# Or change port in docker-compose.yml
```

### Database Issues

**Can't connect to SQL Server:**
```bash
# Check if container is running
docker ps

# Check SQL Server logs
docker logs lettergenerator-db

# Restart container
docker-compose restart lettergenerator-db
```

**Connection string errors:**
- Verify `TrustServerCertificate=True` is set
- Check password matches docker-compose.yml
- Ensure port 1433 is correct

### .NET Issues

**Migration errors:**
```bash
# Ensure Entity Framework tools are installed
dotnet tool install --global dotnet-ef

# Check project references
dotnet ef migrations list
```

**Build errors:**
```bash
# Clean and rebuild
dotnet clean
dotnet restore
dotnet build
```

### Frontend Issues

**npm install fails:**
```bash
# Clear cache
npm cache clean --force

# Remove node_modules
rm -rf node_modules package-lock.json
npm install
```

**Build fails:**
```bash
# Check Node version (must be 18+)
node --version

# Try updating npm
npm install -g npm@latest
```

## Development Workflow

### Making Changes

1. **Backend changes:**
   ```bash
   dotnet build
   dotnet run --project LetterGenerator.Api
   ```

2. **Frontend changes (dev mode):**
   - Changes auto-reload with `npm run dev`
   - For integrated mode, rebuild:
     ```bash
     cd client-app
     npm run build
     cd ..
     dotnet run --project LetterGenerator.Api
     ```

3. **Database changes:**
   ```bash
   dotnet ef migrations add MigrationName --project LetterGenerator.Infrastructure
   dotnet ef database update --project LetterGenerator.Infrastructure
   ```

### Running Tests

```bash
# Run all tests
dotnet test

# Run specific project
dotnet test tests/LetterGenerator.Api.Tests
```

## Production Deployment

### Environment Variables
Set these for production:

```bash
# Database
export ConnectionStrings__DefaultConnection="Server=production-server;Database=LetterGeneratorDb;..."

# CORS
export Cors__AllowedOrigins__0="https://yourdomain.com"

# Security
export ASPNETCORE_ENVIRONMENT="Production"
```

### Build for Production
```bash
dotnet publish -c Release -o ./publish
```

## Useful Commands

### Docker
```bash
# View all containers
docker ps -a

# Stop all services
docker-compose down

# Remove volumes (deletes database)
docker-compose down -v

# View resource usage
docker stats
```

### .NET
```bash
# List all EF migrations
dotnet ef migrations list

# Rollback migration
dotnet ef database update PreviousMigration

# Drop database
dotnet ef database drop
```

### Database Access
```bash
# Connect to SQL Server in container
docker exec -it lettergenerator-db /opt/mssql-tools/bin/sqlcmd \
  -S localhost -U sa -P 'YourStrong@Passw0rd'

# SQL commands once connected:
USE LetterGeneratorDb;
GO
SELECT * FROM LetterTemplates;
GO
EXIT
```

## Next Steps

After setup:

1. Access the application at http://localhost:5000
2. Upload your UEAB PDF templates
3. Create field mappings for your CSV data
4. Generate admission letters

For detailed usage instructions, see the main README.md.