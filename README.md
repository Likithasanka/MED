# ANDtr – Medical Device Safety and Recall Notice Platform (MED)

## Project Overview

MED is a university Software Engineering group project developed to support medical device safety analysis and recall notice management. The platform enables employees to search medical device notices, conduct risk reviews, manage findings and share relevant information with customers.

Customers can access shared findings, review medical device information and provide feedback through a dedicated customer portal.

## Technologies Used

- ASP.NET Core MVC
- C#
- .NET 10
- Entity Framework Core
- SQLite
- Razor Views
- HTML, CSS and JavaScript
- xUnit
- Git and GitHub
- Visual Studio

## Main Features

### Employee Features

- Secure login and logout
- Medical device safety and recall notice searching
- Advanced filtering, sorting and pagination
- Risk review management
- Medical notice selection
- Employee comments
- Finding creation and viewing
- Finding editing and deletion
- Sharing findings with customers
- Viewing customer feedback

### Customer Features

- Customer authentication
- Viewing shared findings
- Accessing associated medical device notices
- Reviewing employee observations
- Submitting customer feedback

### Database and Security Features

- SQLite database integration
- Entity Framework Core migrations
- Automatic FDA dataset importing
- Password hashing
- Role-based authorization
- Anti-forgery token validation
- Record ownership validation
- Relational database integrity

## Project Structure

```text
MED/
├── MED/
│   ├── Controllers/
│   ├── Models/
│   ├── Views/
│   ├── Data/
│   ├── Services/
│   ├── wwwroot/
│   └── Program.cs
├── MED.Tests/
│   ├── Likitha/
│   ├── Navodi/
│   ├── Kushmi/
│   ├── Jenulee/
│   └── Sakuni/
└── README.md
```

## Installation and Execution

### Requirements

- .NET 10 SDK
- Visual Studio or a compatible development environment
- Git

### Step 1 – Clone the Repository

```powershell
git clone https://github.com/Likithasanka/MED.git
```

### Step 2 – Navigate to the Application Directory

```powershell
cd MED/MED
```

### Step 3 – Restore Dependencies

```powershell
dotnet restore
```

### Step 4 – Configure the Demonstration Password

```powershell
dotnet user-secrets set "SeedUsers:InitialPassword" "Demo123!"
```

### Step 5 – Run the Application

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run
```

Open the localhost URL displayed in the terminal.

Alternatively, open the MED project in Visual Studio and run the application using the MED launch profile after completing the password configuration.

## SQLite Database

The application uses SQLite as its relational database, supported by Entity Framework Core.

During the initial application startup in Development mode:

- Database migrations are applied.
- Employee and customer accounts are seeded when the initial password is configured.
- The provided FDA medical device dataset is imported if the Notices table is empty.
- Database record counts are displayed in the application logs.

The local SQLite database is excluded from Git version control and is initialized automatically on each computer.

## Initial Dataset

| Record Type | Total |
|---|---:|
| Employee Accounts | 5 |
| Customer Accounts | 2 |
| FDA Medical Device Notices | 616 |

## Demonstration Login Credentials

| Name | Email Address | Role | Password |
|---|---|---|---|
| Likitha Sanka | likitha@med.local | Employee | Demo123! |
| Chamathsara Navodi | navodi@med.local | Employee | Demo123! |
| Kushmi Abeysinghe | kushmi@med.local | Employee | Demo123! |
| Jenulee Dissanayake | jenulee@med.local | Employee | Demo123! |
| Sakuni Apsara | sakuni@med.local | Employee | Demo123! |
| Kasun | kasun@med.local | Customer | Demo123! |
| Nimal | nimal@med.local | Customer | Demo123! |

These credentials apply to newly seeded demonstration accounts when the initial password is configured as shown above.

Existing passwords are not overwritten by the database seeder.

These accounts are intended for local academic demonstration only and must not be used in production environments.

## Software Testing

The project was tested using manual functional testing, negative testing, boundary value testing, automated controller tests, SQLite database integration tests and combined regression testing.

### Run Automated Tests

From the application directory, run:

```powershell
dotnet test ../MED.Tests/MED.Tests.csproj
```

### Individual Automated Test Results

| Team Member | Total Tests | Passed
|---|---:|---:|
| Likitha | 18 | 18 |
| Navodi | 22 | 22 |
| Kushmi | 22 | 22 |
| Jenulee | 12 | 12 |
| Sakuni | 14 | 14 |
| Total | 88 | 88 |

### Combined Regression Testing

- Total automated tests: 88
- Passed: 88

## Development Team

- Likitha Sanka – Team Leader
- Chamathsara Navodi
- Kushmi Abeysinghe
- Jenulee Dissanayake
- Sakuni Apsara

## Version Control

GitHub was used to manage collaborative development through individual member branches, commits, pull requests, code integration and regression testing.

## Academic Information

- Institution: CINEC Campus
- Module: Software Engineering
- Module Code: MOD003263
- Project: ANDtr Medical Device Safety and Recall Notice Platform
- Year: 2026

## Disclaimer

This software was developed for university assessment and academic demonstration purposes. It is not intended for production use or professional medical safety decision-making.
