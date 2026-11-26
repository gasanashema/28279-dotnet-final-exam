# ASP.NET Core MVC Student Project Guide — Summary & Checklist

Source: [ASP.net_student guide.pdf](file:///d:/Projects/AUCA/Class/Dotnet/final%20exam/ASP.net_student%20guide.pdf)

---

## 1. Student & Project Metadata Required on Cover Sheet
| Field | Value |
| :--- | :--- |
| **Student name** | Shema Philbert Gasana |
| **Student ID** | 28279 |
| **Group** | *TBD* |
| **Project title** | SiteTrack Construction Manager |
| **Database name** | `site_track_construction_manager_db` *(TBD: confirm MySQL/MariaDB vs SQL Server)* |

---

## 2. Project Overview & Expectations
- **Individual Take-Home Project**: Must be independently designed, coded, tested, and explained using **ASP.NET Core MVC** and **C#**.
- **Core Capabilities**: Design an MVC web app, connect it to a relational database, validate user input, and implement full **Create, Read, Update, Delete (CRUD)** operations.
- **Oral Defense / Explanation Readiness**: Must be able to explain models, controller actions, database queries, and every CRUD feature. Marks may be reduced if unable to explain or demonstrate the work.
- **Submitted Functionalities Rule**: *"You must implement all core functionalities that have been submitted during the class sessions"* (referencing the submitted `SiteTrack` SRS document).

---

## 3. Minimum Application Requirements
| Area | Requirement |
| :--- | :--- |
| **Project identity** | Meaningful project title, problem description, and intended users. |
| **MVC structure** | ASP.NET Core MVC with separate **Models**, **Views** (Razor `.cshtml`), and **Controllers**. |
| **Database** | Relational database (**MariaDB/MySQL or SQL Server**, as specified by the lecturer) with at least two related/logically connected tables. |
| **Data operations** | Full **CRUD** (Create, Read, Update, Delete) for at least one main entity (SiteTrack expands this across projects, materials, purchases, usage, workers, attendance, payments, users, etc.). |
| **User interface** | Consistent shared layout (`_Layout.cshtml`), navigation menu, clean forms, and readable data tables/lists. |
| **Validation** | Validate required fields, formats, and numeric/date ranges using Data Annotations + server-side validation; display understandable validation messages. |
| **Database access** | Use parameterized database commands or an ORM such as **Entity Framework Core**. Never concatenate user input into raw SQL. |
| **Testing** | Demonstrate successful CRUD operations and handle common errors (missing input, duplicate identifiers, invalid operations). |

---

## 4. Eight-Step Development Guide
1. **Problem & Domain Definition**: Document problem, purpose, intended users, main managed entities, and refer to submitted functional requirements.
2. **Database Design & Seeding**: Create database and tables with primary keys, foreign keys, data types, constraints, and sample seed records for testing.
3. **ASP.NET Core MVC Setup**: Create an **ASP.NET Core Web App (Model-View-Controller)** project with a project-specific name and confirm the starter app runs.
4. **Database Connectivity**: Install the appropriate database provider/NuGet package, store the connection string in `appsettings.json`, and register the database context/service in `Program.cs`.
5. **Models & Validation**: Create C# model classes representing database entities with Data Annotations and validation rules.
6. **Controllers & Razor Views**: Build controller actions and Razor views using a shared layout for consistent navigation.
7. **CRUD Implementation**: Implement forms and POST/GET controller actions for Insert, List, Update, and Delete backed by the database.
8. **Verification & Testing**: Test valid and invalid submissions, verify database persistence, and fix errors before submission.

---

## 5. Required Pages & UI Features
| Page / Feature | Expected Function |
| :--- | :--- |
| **Home / Dashboard** | Displays the project name, brief introduction, and operational summary. |
| **Navigation menu** | Allows users to navigate smoothly between main pages/modules. |
| **List page** | Displays database records in a readable table or list (with filtering/search where appropriate). |
| **Create page / form** | Accepts validated user input and inserts a new record into the database. |
| **Edit page / form** | Loads an existing record and persists validated updates. |
| **Delete action** | Deletes (or safely blocks deletion when linked records exist) after an explicit confirmation step. |
| **Validation feedback** | Displays field-level/summary validation errors and operation success/error alerts (e.g., `TempData` banners). |

---

## 6. Assessment Criteria (40 Marks Total)
| Assessment Component | Breakdown | Max Marks |
| :--- | :--- | :---: |
| **Project definition & database design** | Clear problem & purpose (2); appropriate DB/table design, keys & fields (4) | **6** |
| **ASP.NET Core MVC structure** | Correct project setup and use of Models, Views, Controllers, and routing (4) | **4** |
| **Database connectivity** | Correct connection configuration and successful database connection (4) | **4** |
| **CRUD implementation** | Create/Insert (4); Read/Display (4); Update (4); Delete (4) | **16** |
| **Interface and usability** | Consistent layout/navigation (2); clear forms and readable record display (2) | **4** |
| **Validation and error handling** | Appropriate input validation (2); meaningful error & duplicate/invalid data handling (2) | **4** |
| **Testing and submission quality** | Demonstrates working features & DB persistence (1); organized source code & brief docs (1) | **2** |
| **TOTAL** | | **40** |

---

## 7. Submission Deliverables
1. **Complete ASP.NET Core MVC Project Source Code** (clean, well-organized, runnable).
2. **Short Project Report (3–5 pages)** covering:
   - Problem statement & objectives
   - Database design (schema / ERD / relationships)
   - Application features & MVC architecture
   - Testing results (valid & invalid scenarios)
3. **Live Demonstration** showing database-backed CRUD operations (if requested by the lecturer).
