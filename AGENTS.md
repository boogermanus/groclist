# Agent Instructions

Do not read, search, analyze, or modify files in any `bin`, `obj`, `dist`, or `node_modules` directory.
Treat these directories as generated build output.

## Layout

- `API/`: .NET 10 Web API (EF Core, SQLite, Identity and JWT)
  - `GrocListApi`: controllers, DI and startup
  - `GrocListApi.Core`: domain models, API models, interfaces, services
  - `GrocListApi.Infrastructure`: `AppDbContext`, repositories, migrations
  - `GrocListApi.Testing`: NUnit and Moq tests
- `groclist/`: Angular 21 and Angular Material frontend

## Commands

From `API/`:

- Run: `dotnet run --project GrocListApi --launch-profile GrocListApi` (http://localhost:5003, Swagger at `/swagger`)
- Test: `dotnet test GrocListApi.sln`
- Add a migration: `dotnet ef migrations add <Name> --project GrocListApi.Infrastructure --startup-project GrocListApi`

From `groclist/`:

- Run: `npm start` (http://localhost:4200)
- Test once: `npm test -- --watch=false --browsers=ChromeHeadless`
  (plain `npm test` stays in watch mode and never exits)
- Build: `npm run build -- --configuration development`
  (the default production build needs the untracked `config.prod.ts`)

Before finishing, run the tests for each side you changed.

## API conventions

- Controllers call services, and services call repositories. Business rules and permission checks belong in services.
- Controllers accept and return API models. Convert with `ToDomainModel()` / `ToApiModel()`.
- Register new services and repositories in `RegisterServiceExtensions.cs`.
- Service and controller methods end in `Async`, except in the auth and info code. Repository methods do not.
- Services throw `HttpRequestException` with a status code for 404/409, and `UnauthorizedAccessException` for access failures. Controllers map these to responses; access failures return 401.
- New controllers need `[Authorize]`; there is no global authorization policy.

## Domain rules

- Owners and shared users can view and update a list, and view, add, update and delete its items.
- Only the owner can delete a list or change who it is shared with.
- Completed lists are read-only. Updates and deletes return 409.

## Frontend conventions

- Use standalone components, lazy `loadComponent` routes, `inject()`, and `@if` / `@for`.
- Make HTTP calls in `src/app/services`, with URLs from `config.ts`.
- Clean up long-lived subscriptions in `ngOnDestroy`.
- When an API model changes, update the matching type in `src/app/interfaces`.

## Tests

- Add service tests for new business rules, including the denied and not-found cases.
- Extend `GroceryServiceTestsBase` for grocery service tests. Its repository mock is strict, so set up every call.

## Do not

- Modify or commit `GrocList.db`, `config.prod.ts`, `appsettings.Production.json` or `deploy.bash`.
- Edit migrations that are already committed; add a new one.
- Upgrade or add packages unless asked.
