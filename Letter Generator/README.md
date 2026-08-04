# UEAB Admission Letter Generator

An enterprise-grade ASP.NET Core Web API with React frontend for generating official admission letters for the University of Eastern Africa, Baraton (UEAB). This system supports multiple letter templates including TVET Institute, Graduate Programs (MED), and Aviation Management/Kenya School of Flying.

## Architecture

- **Backend**: ASP.NET Core 10.0 Web API with Entity Framework Core
- **Frontend**: React 19 with Vite, Tailwind CSS, and React Router
- **Database**: SQL Server (containerized via Docker for development)
- **PDF Generation**: PuppeteerSharp for server-side PDF generation
- **File Processing**: CSV validation, batch job processing, and template management

## Features

- **Template Management**: Upload and manage PDF admission letter templates
- **Field Mapping**: Map CSV columns to PDF form fields automatically
- **Batch Processing**: Generate letters in bulk from student data CSVs
- **Real-time Preview**: Preview letters before generation
- **Audit Logging**: Track all system activities and letter generation
- **Docker Support**: Containerized SQL Server for consistent development

## Quick Start with Docker

### Prerequisites
- Docker Desktop installed and running
- .NET 10.0 SDK
- Node.js 18+ and npm

### Setup Instructions

1. **Clone the repository**
   ```bash
   git clone <repository-url>
   cd Letter Generator
   ```

2. **Start SQL Server container**
   ```bash
   docker-compose up -d
   ```

3. **Configure connection string**
   The docker-compose setup uses SQL Server on port 1433 with these credentials:
   - Server: `localhost,1433`
   - Database: `LetterGeneratorDb`
   - User: `sa`
   - Password: `YourStrong@Passw0rd`

   Update `LetterGenerator.Api/appsettings.json`:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=localhost,1433;Database=LetterGeneratorDb;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;MultipleActiveResultSets=true"
   }
   ```

4. **Restore and build the solution**
   ```bash
   dotnet restore
   dotnet build
   ```

5. **Run database migrations**
   ```bash
   dotnet ef database update
   ```

6. **Build the React frontend**
   ```bash
   cd client-app
   npm install
   npm run build
   cd ..
   ```

7. **Run the application**
   ```bash
   dotnet run --project LetterGenerator.Api
   ```

8. **Access the application**
   - API: http://localhost:5000
   - Frontend: http://localhost:5000
   - Swagger Documentation: http://localhost:5000/swagger

## Development without Docker

If you prefer to use SQL Server LocalDB instead of Docker:

1. Ensure SQL Server LocalDB is installed
2. Update connection string in `appsettings.json`:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=LetterGeneratorDb;Trusted_Connection=True;MultipleActiveResultSets=true"
   }
   ```

## Usage

### Uploading PDF Templates

1. Navigate to the application
2. Go to Templates → Upload Template
3. Select your PDF template file (TVET, MED, or Aviation)
4. Provide template name and description
5. The system will automatically extract form fields

### Mapping CSV Fields

1. Upload a CSV file with student data
2. The system will validate the CSV structure
3. Map CSV columns to template fields
4. Save the field mappings

### Generating Letters

1. Select a template
2. Upload or select a CSV file
3. Choose output mode (Print/Export PDF or Email)
4. Submit batch job
5. Monitor progress and download generated letters

## Project Structure

```
Letter Generator/
├── LetterGenerator.Api/          # ASP.NET Core Web API
│   ├── Controllers/              # API endpoints
│   ├── Services/                 # Business logic
│   ├── Helpers/                  # Utility classes
│   └── wwwroot/                  # Static files (built React app)
├── LetterGenerator.Core/         # Domain entities and interfaces
├── LetterGenerator.Infrastructure/# Data access and external services
├── client-app/                   # React frontend
│   ├── src/
│   │   ├── LetterWizard.jsx     # Main application component
│   │   ├── main.jsx             # React entry point
│   │   └── index.css            # Global styles
│   └── package.json
├── tests/                        # Test projects
├── docker-compose.yml            # Docker services configuration
└── Dockerfile                    # Application container build
```

## API Endpoints

### Templates
- `GET /api/templates` - List all templates
- `GET /api/templates/{id}` - Get template details
- `POST /api/templates` - Create new template
- `POST /api/templates/upload` - Upload PDF template
- `PUT /api/templates/{id}/mappings` - Update field mappings

### Letters
- `POST /api/letters/generate` - Generate single letter
- `POST /api/letters/preview` - Preview letter with data

### Batch Jobs
- `POST /api/batchjobs` - Submit batch job
- `GET /api/batchjobs/{id}` - Get batch job status
- `GET /api/batchjobs` - List batch jobs

## Optional Hardening and Runtime Integrations

### AV Scanning (ClamAV/nClam)
The `FileScanService` attempts to use `nClam.ClamClient` at runtime via reflection. To enable:
- Install and run `clamd` (ClamAV daemon) on a reachable host
- Add the `nClam` NuGet package to the API project
- Configure `ClamD:Host` and `ClamD:Port` in `appsettings.json`

### HTML Sanitizer
The app prefers `Ganss.XSS.HtmlSanitizer` at runtime if the assembly is available. Otherwise it falls back to a conservative regex-based sanitizer in `LetterGenerator.Api/Helpers/SimpleHtmlSanitizer.cs`.

## Security Notes

- The repository currently reports warnings about `SixLabors.ImageSharp` v1.0.4. This package appears as a transient dependency and should be upgraded before production deployment.
- Ensure proper CORS configuration for production environments
- Use HTTPS in production environments
- Implement proper authentication and authorization for production use

## CI/CD

A GitHub Actions workflow has been added at `.github/workflows/ci.yml` to build the solution and run server tests and client build.

## Troubleshooting

### Database Connection Issues
- Ensure Docker Desktop is running
- Check that SQL Server container is running: `docker ps`
- Verify connection string matches docker-compose configuration
- Check SQL Server logs: `docker logs lettergenerator-db`

### Frontend Build Issues
- Clear node_modules: `rm -rf node_modules package-lock.json`
- Reinstall dependencies: `npm install`
- Check Node.js version: `node --version` (should be 18+)

### PDF Generation Issues
- Ensure Puppeteer Chrome path is configured correctly
- Check that required fonts are installed on the system
- Verify PDF templates have valid form fields

## Contributing

1. Create a feature branch
2. Make your changes
3. Run tests and build
4. Submit a pull request

## License

[Specify your license here]
