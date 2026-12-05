# TableReserve 🍽️
### Restaurant Reservation and Management System

TableReserve is a web-based restaurant reservation and management application built using **ASP.NET Core MVC (.NET 8)**. It provides customers with an easy way to discover restaurants, explore menus, and reserve tables, while allowing restaurant managers to manage their restaurant operations through a dedicated dashboard.

The application includes customer, manager, and administrator functionalities with a responsive user interface.

## ✨ Features

### 1. Customer Module
- Browse available restaurants.
- View restaurant details and menus.
- Explore dishes and their prices.
- Check table availability based on booking details.
- Reserve tables by selecting the date, time, and number of guests.
- View existing reservations.
- Cancel reservations.
- Pre-order menu items.

### 2. Restaurant Management Module
- Manage restaurant menu items.
- Add new dishes and update existing dishes.
- Manage menu details and pricing.
- View and manage restaurant reservations.
- Manage dining tables and their availability.

### 3. Admin Module
- Access administrative functionalities.
- Manage and oversee platform operations.

### 4. Peak-Hour Reports
- Generate reservation reports for selected date ranges.
- Filter reports by restaurant.
- View reservation counts and customer covers across different time slots.
- Visualize peak-hour activity.
- Export report data in CSV format.

## 🎨 User Interface

The application features a redesigned, responsive interface with a consistent visual theme.

- Forest-green, gold, and cream color palette.
- Responsive layouts using Bootstrap.
- Styled restaurant listings and detail pages.
- Improved reservation and menu management interfaces.
- Consistent navigation and page layouts.
- User-friendly forms and interactive elements.

## 🛠️ Tech Stack

| Layer | Technologies |
|---|---|
| Backend | C#, ASP.NET Core MVC (.NET 8) |
| Frontend | Razor Views, HTML, CSS, Bootstrap |
| Interactivity | JavaScript, jQuery, AJAX |
| Database | Microsoft SQL Server 2022 |
| ORM | Entity Framework Core |
| Database Environment | Docker Desktop |

## 🏗️ Architecture

TableReserve follows the Model-View-Controller (MVC) architecture.

- **Models:** Represent application data.
- **Views:** Display the user interface using Razor.
- **Controllers:** Handle requests and application workflows.
- **Entity Framework Core:** Handles communication between the application and SQL Server.
- **SQL Server:** Stores application data, including users, restaurants, menu items, tables, and reservations.

SQL Server is hosted in a Docker container for the development environment.

## 📁 Project Structure

```text
TableReserve/
│
├── src/
│   └── TableReserve.Web/
│       ├── Controllers/
│       ├── Models/
│       ├── Views/
│       │   ├── Acc/
│       │   ├── Manage/
│       │   ├── Menu/
│       │   ├── Reports/
│       │   ├── Reservations/
│       │   └── Restaurants/
│       │
│       ├── wwwroot/
│       │   ├── css/
│       │   ├── js/
│       │   └── images/
│       │
│       ├── appsettings.json
│       └── Program.cs
│
└── README.md
```

## 🚀 Running the Project Locally

### Prerequisites
- .NET 8 SDK
- Docker Desktop
- Visual Studio Code or Visual Studio
- Git

### Steps

**1. Clone the repository**

```bash
git clone YOUR_REPOSITORY_URL
```

**2. Navigate to the project directory**

```bash
cd TableReserve
```

**3. Start the SQL Server Docker container**

Ensure the configured SQL Server container is running in Docker Desktop.

**4. Configure the database connection**

Update the connection string in your local configuration according to your SQL Server setup. Keep credentials out of source control.

**5. Run the application**

```bash
dotnet run --project "src/TableReserve.Web"
```

**6. Open the application**

Open the localhost URL displayed in the terminal.

## 📊 Key Highlights

- Role-based application workflows for customers, managers, and administrators.
- Restaurant discovery and table reservation functionality.
- Menu and dining table management.
- Database integration using Entity Framework Core and SQL Server.
- Peak-hour reporting with CSV export.
- Responsive frontend with a consistent UI design.

## 👩‍💻 Project Focus

This project demonstrates the development of a restaurant management application using ASP.NET Core MVC, database integration, frontend design, and interactive web functionality.

**TableReserve – Making restaurant reservations simpler.**
