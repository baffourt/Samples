# UEAB Letter Generator - Complete Requirements Document

## 🎯 Project Goal
Create a web application that allows university staff to generate admission letters for students by filling in PDF templates with student data from CSV files.

---

## 📐 System Architecture (Beginner Explanation)

### What is this system?
Think of this like a digital form filler. Instead of manually typing student information into admission letters, the system:
1. Takes a PDF template (like a blank admission letter)
2. Takes a CSV file with student data (like a spreadsheet)
3. Automatically fills in the PDF with each student's information
4. Generates completed PDF letters

### Three Main Parts:
1. **Frontend** - What users see and click (web interface)
2. **Backend** - The brain that processes requests (server)
3. **Database** - Where we store information (data storage)

---

## 🎨 Frontend Requirements (What Users See)

### User Interface Components:

#### 1. **Upload PDF Template Page**
- **What it does**: Let users upload PDF admission letter templates
- **What users see**:
  - File upload button for PDF files
  - Template name input field
  - Description text area
  - Program type dropdown (TVET, Graduate, Aviation)
  - "Upload" button
- **What happens when uploaded**:
  - System checks if PDF has fillable form fields (AcroFields)
  - Shows how many fields were detected
  - Stores template in database

#### 2. **Upload Student Data Page**
- **What it does**: Let users upload CSV files with student information
- **What users see**:
  - File upload button for CSV files
  - Table showing uploaded data preview
  - Field mapping interface (connect CSV columns to PDF fields)
  - "Continue" button
- **What happens when uploaded**:
  - System reads CSV file
  - Shows first few rows of data
  - Let users match CSV columns to PDF form fields

#### 3. **Generate Letters Page**
- **What it does**: Generate completed PDF letters
- **What users see**:
  - Summary of selected template and data
  - Generation progress indicator
  - Download button for completed PDFs
  - Preview button to see sample letter
- **What happens**:
  - System fills PDF template with each student's data
  - Generates individual PDF files
  - Shows progress as letters are created

#### 4. **Template Management Page**
- **What it does**: View, edit, delete saved templates
- **What users see**:
  - List of all uploaded templates
  - Edit button for each template
  - Delete button for each template
  - "Upload new template" button

### Technical Requirements:
- **Framework**: React with Vite (JavaScript library for building user interfaces)
- **Styling**: Tailwind CSS (for making it look good)
- **Responsiveness**: Must work on desktop computers
- **Browser Support**: Chrome, Firefox, Edge, Safari

---

## ⚙️ Backend Requirements (The Brain)

### API Endpoints (Communication Points):

#### 1. **Template Management**
- `POST /api/templates/upload` - Upload new PDF template
  - Input: PDF file + template metadata
  - Output: Template ID + detected field count
  - Logic: Extract AcroFields from PDF, save to database

- `GET /api/templates` - Get all templates
  - Output: List of templates with metadata
  - Logic: Query database for all templates

- `GET /api/templates/{id}` - Get specific template
  - Input: Template ID
  - Output: Template details + field mappings
  - Logic: Query database for specific template

- `DELETE /api/templates/{id}` - Delete template
  - Input: Template ID
  - Output: Success message
  - Logic: Remove from database and delete files

#### 2. **Field Detection**
- `POST /api/templates/detect-fields` - Detect form fields in PDF
  - Input: PDF file
  - Output: List of detected AcroFields with names and types
  - Logic: Use PdfSharp to read PDF form fields

#### 3. **PDF Generation**
- `POST /api/letters/generate` - Generate admission letters
  - Input: Template ID + CSV data + field mappings
  - Output: Generated PDF files (or batch job ID)
  - Logic: Fill PDF template with data using PdfSharp

- `POST /api/letters/preview` - Preview single letter
  - Input: Template ID + sample data
  - Output: Preview PDF or HTML
  - Logic: Generate one sample letter

#### 4. **Batch Processing**
- `POST /api/batchjobs` - Start batch generation
  - Input: Template ID + CSV file + field mappings
  - Output: Batch job ID
  - Logic: Queue job for background processing

- `GET /api/batchjobs/{id}` - Check batch job status
  - Input: Batch job ID
  - Output: Status (Pending, Processing, Completed, Failed) + progress
  - Logic: Check background job status

### Technical Requirements:
- **Framework**: ASP.NET Core 10.0 (Microsoft's web framework)
- **Language**: C# (programming language)
- **PDF Processing**: PdfSharpCore (library for PDF manipulation)
- **CSV Processing**: Built-in C# capabilities
- **Authentication**: None required (for now)
- **CORS**: Allow frontend to communicate with backend

---

## 💾 Database Requirements (Data Storage)

### Database Tables:

#### 1. **LetterTemplates** (Stores PDF templates)
```sql
Columns:
- Id (unique identifier)
- Name (template name, e.g., "TVET Admission Letter")
- Description (what this template is for)
- ProgramType (TVET, Graduate, Aviation)
- PdfFilePath (where PDF file is stored)
- BodyHtml (HTML template for letter content)
- BaseCss (CSS styling for letter)
- DefaultHeaderLogoUrl (URL for university logo)
- DefaultSignatureImageUrl (URL for signature)
- DefaultSignatoryName (name of person signing)
- DefaultSignatoryTitle (title of person signing)
- IsActive (whether template is usable)
- CreatedAt (when created)
- LastModified (when last updated)
```

#### 2. **TemplateFields** (Stores form field mappings)
```sql
Columns:
- Id (unique identifier)
- LetterTemplateId (which template this belongs to)
- FieldName (name of field in PDF, e.g., "StudentName")
- Label (human-readable label, e.g., "Student Name")
- FieldType (Text, Checkbox, etc.)
- IsRequired (whether field must be filled)
- CsvColumnName (which CSV column maps to this field)
- DisplayOrder (order to show fields in UI)
- CreatedAt (when created)
```

#### 3. **TemplateAssets** (Stores images/logos)
```sql
Columns:
- Id (unique identifier)
- LetterTemplateId (which template this belongs to)
- Name (asset name, e.g., "University Logo")
- AssetType (Logo, Signature, Crest)
- Url (where image is stored)
- FileKey (storage identifier)
- ProgramType (which program this asset is for)
- CreatedAt (when created)
```

#### 4. **GeneratedLetterLogs** (Tracks generated letters)
```sql
Columns:
- Id (unique identifier)
- LetterTemplateId (which template was used)
- StudentName (name of student)
- StudentEmail (email of student)
- GeneratedAt (when letter was generated)
- PdfFilePath (where generated PDF is stored)
- Status (Success, Failed)
- ErrorMessage (if generation failed)
```

#### 5. **BatchJobs** (Tracks batch processing)
```sql
Columns:
- Id (unique identifier)
- LetterTemplateId (which template was used)
- CreatedBy (who started the batch)
- TotalRecords (how many students)
- CompletedRecords (how many completed)
- FailedRecords (how many failed)
- Status (Pending, Processing, Completed, Failed)
- OutputMode (Print, Email)
- CreatedAt (when started)
- CompletedAt (when finished)
```

#### 6. **AuditLogs** (System activity tracking)
```sql
Columns:
- Id (unique identifier)
- Action (what happened, e.g., "Template uploaded")
- EntityType (what type of entity, e.g., "Template")
- EntityId (which entity)
- ChangesMade (what changed)
- PerformedBy (who did it)
- PerformedAt (when it happened)
```

### Technical Requirements:
- **Database**: SQL Server (Microsoft's database)
- **ORM**: Entity Framework Core (helps C# talk to database)
- **Connection**: Docker container for SQL Server
- **Migrations**: Automatic schema updates
- **Backup**: Local file system storage

---

## 🔄 Complete User Flow

### Step 1: Upload Template
1. User navigates to "Upload Template" page
2. User fills in template name, description, program type
3. User selects PDF file from computer
4. User clicks "Upload"
5. System validates PDF has form fields
6. System stores PDF and metadata in database
7. System shows success message with field count

### Step 2: Upload Student Data
1. User navigates to "Upload Data" page
2. User selects CSV file from computer
3. System reads CSV and shows preview
4. System shows field mapping interface
5. User maps CSV columns to PDF fields
6. User clicks "Continue"
7. System saves field mappings

### Step 3: Generate Letters
1. User navigates to "Generate Letters" page
2. System shows summary of template and data
3. User clicks "Generate"
4. System processes each student record
5. System fills PDF template with student data
6. System generates individual PDF files
7. System shows progress indicator
8. User downloads completed PDFs

---

## 🎯 Success Criteria

### Must Have (Critical):
- ✅ Users can upload PDF templates
- ✅ System detects and displays PDF form fields
- ✅ Users can upload CSV student data
- ✅ Users can map CSV columns to PDF fields
- ✅ System generates completed PDF letters
- ✅ Users can download generated PDFs
- ✅ System stores templates in database
- ✅ System tracks generation history

### Should Have (Important):
- ✅ Users can preview letters before generation
- ✅ System handles large CSV files (100+ students)
- ✅ Users can edit saved templates
- ✅ System shows generation progress
- ✅ Users can delete old templates
- ✅ System validates data before generation

### Nice to Have (Enhancements):
- ✅ Batch email sending functionality
- ✅ Template versioning
- ✅ User authentication
- ✅ Advanced field mapping (auto-detect)
- ✅ Template sharing between users

---

## 🚨 Current Issues to Fix

### Frontend Issues:
1. **Upload button not working** - Button clicks but doesn't trigger upload
2. **File selection not updating state** - Selected file not recognized
3. **API connection errors** - Frontend can't connect to backend
4. **Error handling missing** - No user feedback when things fail

### Backend Issues:
1. **AcroField detection not working** - PDF fields not being detected
2. **File upload endpoint issues** - Upload may be failing silently
3. **CORS configuration** - May be blocking frontend requests
4. **Error logging insufficient** - Hard to debug issues

### Database Issues:
1. **Migration problems** - Database schema not applying correctly
2. **Seed data issues** - Sample templates not loading
3. **Connection strings** - Docker connection may be unstable

---

## 📋 Implementation Priority

### Phase 1: Core Functionality (Week 1)
1. Fix frontend upload button functionality
2. Fix API connection (CORS/proxy)
3. Get basic PDF upload working
4. Get basic CSV upload working
5. Generate single PDF letter

### Phase 2: Data Management (Week 2)
1. Implement field mapping interface
2. Add template CRUD operations
3. Implement batch processing
4. Add progress tracking
5. Fix database migrations

### Phase 3: Polish & Testing (Week 3)
1. Add error handling throughout
2. Add user feedback messages
3. Test with real UEAB PDFs
4. Test with real student data
5. Performance optimization

---

## 🎓 Learning Resources (For Beginner Understanding)

### Frontend (React):
- React basics: https://react.dev/learn
- State management: https://react.dev/learn/state-a-component-s-memory
- Forms: https://react.dev/learn/referencing-values-with-refs

### Backend (ASP.NET Core):
- Getting started: https://learn.microsoft.com/en-us/aspnet/core/getting-started/
- API controllers: https://learn.microsoft.com/en-us/aspnet/core/web-api/
- File uploads: https://learn.microsoft.com/en-us/aspnet/core/mvc/models/file-uploads

### Database (Entity Framework):
- Introduction: https://learn.microsoft.com/en-us/ef/core/get-started/
- Migrations: https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/

### PDF Processing:
- PdfSharp documentation: https://www.pdfsharp.net/

---

## ❓ Questions for You

1. **Scale**: How many students will you typically process at once? (10, 100, 1000+)
2. **Users**: How many people will use this system? (1 person, small team, entire department)
3. **Templates**: How many different letter templates do you need? (3, 10, 50+)
4. **Deployment**: Where will this run? (Local computer, university server, cloud)
5. **Timeline**: When do you need this working by?
6. **Priority**: What's most important - getting it working quickly, or having it work perfectly?
7. **Modifications**: Will you need to modify the system yourself in the future?

---

## 📝 Next Steps

Once you review this requirements document, we should:
1. Discuss any changes or additions you want
2. Prioritize which features to implement first
3. Start fixing the current issues systematically
4. Test each component before moving to the next
5. Ensure the system matches your actual needs

Please let me know:
- Does this match what you need?
- What should be changed?
- What should be added?
- What should be removed?
