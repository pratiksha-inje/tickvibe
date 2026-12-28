# TickVibe

Role-based ASP.NET Core help desk with ticket assignment, deadlines, threaded replies, feedback and reporting.

## Project structure

Pages contains the customer and staff screens. Data holds the SQLite model, support tables and email service.

## Run locally

Use the .NET 10 SDK. Run dotnet build and dotnet run --launch-profile http. Open http://localhost:5041 and register a test customer.

## Verification and limitations

The app accepts loopback traffic. Keep the SQLite database and email credentials outside Git. See the operator guide below.

Use environment variables for credentials. Keep database files, logs and local settings out of commits.


Run Start-TickVibe.cmd and open http://localhost:5041. Loopback access only. To rebuild, run dotnet build in that folder. The default database is %LOCALAPPDATA%\TickVibe\tickets-v1.db. Stop the server before backing up the database and any SQLite sidecar files together. Set TicketDatabase to an absolute path to isolate a test run.

## Access
Register a customer with a unique email and a password of at least 12 characters. Copy the Account ID under the queue, stop the app and run the command below from the project folder after replacing ACCOUNT_ID. Restart and sign in again.

    dotnet run --no-build --no-launch-profile -- --admin ACCOUNT_ID

Use --leader or --agent for staff. These commands grant access and do not downgrade previous grants. Only grant access to trusted staff. All staff can view the whole support queue and its documents. Administrators manage accounts and categories in Team. Leaders can assign, transfer, extend deadlines and reject requests.

## Pages and data
- Pages/Index handles the queue, search, ticket creation, replies, claim, start, resolve, reopen, rating and close. An open thread checks for changes every eight seconds. Copy drafts before refreshing a changed ticket.
- Pages/Work handles subject edits, assignment, holds, escalations, deadline changes and document access. PDF, JPEG and PNG up to 2 MiB are stored in SQLite. File signature checks do not scan for malware.
- Pages/Inbox shows unread activity and a UTC due-date filter. Pages/Help manages support articles. Pages/Report shows status, categories, ratings and items waiting over 24 hours. Pages/Export downloads CSV. Use Print to save PDF.
- Data/ApplicationDbContext.cs and Data/Support.cs map support data. Program.cs configures Identity and startup. Pages/Recovery uses Identity email codes for confirmed accounts. Configure Smtp__Host, Smtp__Port, Smtp__From, Smtp__Username and Smtp__Password through environment variables. Never commit secrets. The local recovery endpoint allows six requests per five minutes across users. Authenticator setup is available via 2FA.
- This is a web implementation of the primary workflows. The old WinForms project now builds with local DLLs when the GSTLibTicketingTool source is absent. No historical database import was performed. Team includes cascading country, state and city selectors from the legacy lookup tables and a manual override. Dashboard shows role-specific queues, deadlines and workload. Feedback includes service, staff and satisfaction ratings. Print or save PDF uses the browser. Standalone desktop windows and exact native report layouts have not been replicated. Live SMTP and authenticator enrollment remain unverified.

