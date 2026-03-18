# Creolive Digital Blogs

`Creolive Digital Blogs` is an ASP.NET Core MVC application for publishing and managing blog content. It serves public article pages from local HTML files and includes a small admin area for creating, editing, reordering, publishing, and deleting articles.

## Stack

- ASP.NET Core MVC
- .NET 10
- File-based content storage in `App_Data`
- Cookie authentication for the admin area

## Project Structure

- `Controllers/` contains the MVC controllers for the public site and admin area.
- `Views/` contains Razor views.
- `Services/FileArticleRepository.cs` loads and persists article metadata and HTML content.
- `App_Data/articles.json` stores article metadata.
- `App_Data/Articles/` stores the article HTML files.
- `wwwroot/` contains static assets.

## Run Locally

1. Install the .NET 10 SDK.
2. From the project directory, run:

```powershell
dotnet run
```

3. Open the local URL shown in the terminal.

## Admin Area

The admin interface is available under `/cd-admin`. It allows you to:

- create new articles
- edit existing articles
- reorder article display positions
- publish or unpublish content
- delete articles

## Notes

- Article content is stored on disk, so deployments should preserve the `App_Data` folder.
- The repository includes seeded article content for initial setup.

## Licence

See [LICENCE.md](LICENCE.md).
