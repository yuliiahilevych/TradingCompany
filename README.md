# TradingCompany

A store management app written in C# (.NET 10). It has a console app, a WPF desktop app and an ASP.NET Core MVC website, and all of them use the same database and business logic.

I made this project during my university .NET course. Each assignment added a new part to the same solution.

## Projects

### StoreDTO
Simple classes for passing data between layers (products, categories, users, price history).

### StoreDAL.EF
Works with the database through Entity Framework Core. Each table has its own DAL class with an interface.

### StoreDB.BL
Business logic: what is allowed and what is not. For example, a product can only be deleted after it is blocked, and products in a deleted category get blocked. Also handles login and password hashing.

### TradingCompany
Console app with a menu. Manager and seller accounts are created here.

### StoreViewModels + StoreDB.WPF
Desktop app made with WPF using the MVVM pattern.

### Store.Mvc
The website, made with ASP.NET Core MVC.

## Stack

* C# / .NET 10
* ASP.NET Core MVC, Razor views and tag helpers
* WPF (MVVM)
* Entity Framework Core 10
* Microsoft SQL Server
* AutoMapper
* Microsoft.Extensions.DependencyInjection
* Microsoft.Extensions.Logging
* ASP.NET Core localization (`.resx`, Ukrainian / English)
* Cookie authentication with claims
* DataAnnotations and jQuery Validation
* Bootstrap
* NUnit, Moq, EF Core InMemory, WebApplicationFactory

## Features

The app is built for the **Product Manager** role. A manager can:

* log in and log out
* create and edit categories
* mark a category as deleted (all its products are blocked) and restore it
* add products to a category
* change the product name, purchase price and selling price
* see the price history of a product
* block and unblock products
* delete blocked products
* search products by name and filter them by category
* sort the table by any column

Other things in the website:

* only users with the manager role can open the manager pages; other users see an "Access denied" page, and the attempt is written to the log
* form validation in the browser and on the server, plus checks in the business logic
* a check that a product name is not already used in the same category
* logging of user actions
* Ukrainian and English versions of the pages
* custom error pages (404 and 500)
* the database connection string is kept in User Secrets, not in the code

## Database

![Database diagram](diagram2.0.png)

Tables: categories, products, price history, roles and users. Passwords are not stored as plain text, only as a hash with a salt.

## Run

You need the .NET 10 SDK and SQL Server. The WPF app runs only on Windows.

1. Create the database using the diagram above and add two roles to `tblRole`: `ProductManager` and `Seller`.

2. Add the connection string for the website. In the `Store.Mvc` folder run:
   `dotnet user-secrets set "ConnectionStrings:StoreDB" "your connection string"`

3. For the console and WPF apps, create `appsettings.json` in the project folder:
   `{ "ConnectionStrings": { "StoreDB": "your connection string" } }`

4. Run the console app and create a manager account.

5. Start the website: `dotnet run --project Store.Mvc`

## Testing

Run all tests with `dotnet test`.

Implemented:

* tests for the database layer (`StoreDAL.Tests`)
* tests for the business logic (`StoreBL.Tests`)
* tests for the WPF view models (`StoreViewModels.Tests`)
* unit tests for the website controllers, using Moq (`Store.Mvc.Tests`)
* integration tests that start the whole website in memory and check, for example, that a guest is sent to the login page and a seller gets "Access denied" (`SiteIntegrationTests`)
