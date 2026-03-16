# Debugging the Register Action

1. Open the workspace folder in VS Code so the new `.vscode/launch.json` is detected.
2. Set a breakpoint inside `AccountController.Register(RegisterViewModel)`.
3. Press `F5` (or run "Debug Register (MvcLoginDemo)") to start the debugger.
4. VS Code launches `dotnet build`, starts the site on `https://localhost:7117` / `http://localhost:5110`, and opens your default browser.
5. Browse to `/Account/Register` (or use the app navigation) and submit the form; execution pauses on the breakpoint so you can inspect request data.
