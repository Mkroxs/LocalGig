# Local Gig

A .NET MAUI Android app that connects clients with workers nearby for small jobs: plumbing, tutoring, delivery, cleaning and more. It has three user levels: **Client**, **Worker** and **Admin**.

## Demo accounts

| Role   | Email                | Password |
|--------|----------------------|----------|
| Client | maria@localgig.com   | maria123 |
| Worker | juan@localgig.com    | juan123  |
| Admin  | admin@localgig.com   | admin123 |

Other seeded users (password `demo123`): liza@ and ben@ (clients), pedro@, ana@ and mark@ (workers), all `@localgig.com`.
The sign-in screen has **Client / Worker / Admin** buttons that fill these in. **Profile → Reset demo data** restores the original data.

## Run it

- **Visual Studio 2022:** open `LocalGig.csproj`, pick an Android emulator or a USB phone, and press Run.
- **Command line:** `dotnet build -f net9.0-android`.
- **Phone without Visual Studio:** copy `publish/com.localgig.app-Signed.apk` to the phone, open it, and allow "Install unknown apps".

## Requirement 1: Database connection

- **SQLite** (`sqlite-net-pcl`) keeps a local file, `localgig.db3`, in the app's private folder. It is created and seeded on first launch (`Data/AppDatabase.cs`, `Data/Seed.cs`).
- **12 tables:** Users, WorkerProfiles, Categories, Gigs, Applications, Transactions, TransactionLogs, Wallets, WalletLedger, Reviews, Notifications, UserReports (`Models/Models.cs`).
- **Store, retrieve, update and manage:**
  - register and log in, with salted SHA-256 passwords;
  - post, edit and delete gigs;
  - search and filter;
  - apply, accept and reject applications;
  - worker profiles and reviews;
  - admin block/unblock, categories CRUD, gig removal and reports.

## Requirement 2: Transactions

- **Status flow:** a transaction is created when a client hires a worker, with a reference like `LG-20261207-0001`. It moves **Pending → Ongoing → For Confirmation → Completed**, or ends **Cancelled**.
- **Payment:**
  - **Wallet:** the client is debited, the worker is credited 95%, and the platform records a 5% service fee.
  - **Cash:** the client confirms they paid, then the worker confirms they received it. The fee is taken from the worker's wallet.
- **All-or-nothing:** every money step runs in **one SQL transaction** (`RunInTransactionAsync`). If any step fails, for example on an insufficient balance, everything rolls back and nothing is saved (`Services/TransactionService.cs`).
- **Other money features:**
  - pay in advance (the money is held);
  - cancel with a reason and an automatic refund;
  - disputes, with an admin force-cancel and refund;
  - simulated GCash cash-in;
  - wallet ledger, history filtered by status and date, a timeline (audit log), and a receipt with a rating.

## Tests

`../LocalGig.Tests` runs the real data and transaction code on the desktop against a fresh database. It covers:

- seed data and login;
- the full hire → pay flow with exact amounts (₱800 → worker ₱760, fee ₱40);
- rollback on an insufficient balance;
- the cash flow, and refund on cancel;
- filters, reports and blocking.

```
cd ../LocalGig.Tests
dotnet run
```
