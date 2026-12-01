# EduNova — Student Management System

EduNova is a full-stack student management platform designed to simplify student administration, course management, enrolments and academic grading.

The project evolved from a C# Windows Forms desktop application into a modern, cloud-hosted web application with an ASP.NET Core backend and PostgreSQL database.

## Live Application

- **Website:** [EduNova](https://edunova-farshad.duckdns.org)
- **Source Code:** [GitHub Repository](https://github.com/farshadfazeen/student-management-system)

## Features

- Administrator authentication
- Dashboard with academic statistics
- Student management
- Course management
- Enrollment management
- Academic grading system
- CRUD operations
- Search and record filtering
- Responsive web interface
- Persistent cloud database storage
- Input validation and error handling

## Technology Stack

| Component | Technology |
|---|---|
| Frontend | HTML5, CSS3, JavaScript |
| Backend | C#, ASP.NET Core 10 |
| API | REST API |
| Database | PostgreSQL |
| Database Provider | Supabase |
| Database Driver | Npgsql |
| Authentication | Cookie-based authentication |
| Cloud Hosting | AWS EC2 |
| Operating System | Ubuntu Linux |
| Reverse Proxy | Nginx |
| Service Management | systemd |
| DNS | DuckDNS |
| HTTPS | Let's Encrypt |
| Version Control | Git and GitHub |

## System Architecture

Browser → HTTPS → Nginx → ASP.NET Core API → Npgsql → Supabase PostgreSQL

The frontend communicates with the backend through same-origin REST API requests. The backend processes application logic, authentication and database operations.

The application is hosted on an AWS EC2 Linux instance and managed as a persistent systemd service.

## Database Design

| Table | Purpose |
|---|---|
| Students | Stores student information |
| Courses | Stores course details |
| Enrollments | Connects students with courses |
| Grades | Stores academic results |

The database uses primary keys, foreign keys and composite keys to maintain relational data integrity.

## Project Structure

- `frontend/` — Web interface, styles, JavaScript and assets
- `EduNova.Api/` — ASP.NET Core backend
- `Resources/` — Original desktop application resources
- `Properties/` — Desktop application configuration
- `database_setup.sql` — Original SQL Server schema
- `database_postgresql.sql` — PostgreSQL schema
- `START-EDUNOVA.ps1` — Local web application startup script
- Root C# files — Original Windows Forms implementation

## Running the Web Application Locally

### Requirements

- .NET 10 SDK
- PostgreSQL or Supabase database
- Git

### Setup

1. Clone the repository.
2. Execute `database_postgresql.sql` in your PostgreSQL database.
3. Configure the `ConnectionStrings:EduNova` connection string using .NET user secrets or environment variables.
4. Configure the `EDUNOVA_PASSWORD` environment variable.
5. Run `START-EDUNOVA.ps1` using PowerShell.
6. Open `http://127.0.0.1:5501` in your browser.

Database credentials and application passwords must not be committed to GitHub.

## Original Desktop Application

The original implementation is preserved in the repository.

Technologies:

- C#
- Windows Forms
- .NET Framework 4.8
- Microsoft SQL Server
- ADO.NET

The original application can be accessed through the `v1.0-original` Git tag.

## Project Evolution

The modernization process involved:

- Converting a desktop application into a web-based platform.
- Developing a responsive frontend.
- Implementing an ASP.NET Core REST API.
- Migrating from SQL Server to PostgreSQL.
- Integrating a cloud-hosted relational database.
- Configuring authentication and secure database connections.
- Publishing the application for Linux.
- Deploying the application to AWS EC2.
- Configuring Nginx, DNS and HTTPS.
- Performing local and deployed functional testing.

## Testing

Manual functional testing covered authentication, dashboard functionality, student management, course management, enrollments, grades and database persistence.

The application is a portfolio demonstration and should use fictional data only. Additional automated testing, rate limiting and production security hardening are potential improvements.

## Skills Demonstrated

- Full-stack web development
- C# and ASP.NET Core
- REST API development
- Relational database design
- Database migration
- Authentication
- CRUD operations
- Responsive frontend development
- Linux server administration
- AWS cloud deployment
- Reverse proxy configuration
- HTTPS and SSL configuration
- Debugging and troubleshooting
- Git version control

## Developer

**M Farshad**

Software Development Portfolio

[GitHub Profile](https://github.com/farshadfazeen)