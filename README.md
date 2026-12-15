# Viajecitos SA + Aerolineas Condor

Flight ticket sales system integrated through SOAP (.NET 10 + CoreWCF), with the database on Amazon RDS for SQL Server.

- Requirements: `docs/Aerolineas.docx`
- Plan: `docs/PLAN-VIAJECITOS.md`
- Local fallback database: create `.env` with `MSSQL_SA_PASSWORD`, then `docker compose up -d sqlserver`.

## Run locally

1. Server (Aerolineas Condor, port 5001):
   `cd "04. SERVIDOR/WS_CONDOR_DOTNET_SOAP"`, then `dotnet user-secrets set "ConnectionStrings:Condor" "<connection string>"` and `dotnet run`.
2. Web (Viajecitos SA, port 5002): `cd "04. CLIWEB/WEB_VIAJECITOS_DOTNET_SOAP"` and `dotnet run`.
   The SOAP URL is `Condor:BaseUrl` in `appsettings.json`. To scan the payment QR from a phone, set `Mashups:PublicBaseUrl` to `http://<LAN IP>:5002`.
3. Shared SOAP proxy (generated with `dotnet-svcutil` from the WSDL): `shared/CondorClient`.
4. Console: `dotnet run --project "04. CLICON/CON_VIAJECITOS_DOTNET_SOAP" -- http://localhost:5001`
5. Desktop (WinForms, Windows only): `dotnet run --project "04. CLIESC/ESC_VIAJECITOS_DOTNET_SOAP" -- http://localhost:5001`
6. Mobile (.NET MAUI Android): `dotnet build -t:Run -f net10.0-android "04. CLIMOV/MOV_VIAJECITOS_DOTNET_SOAP"` with an emulator running.
   The emulator reaches the host at `http://10.0.2.2:5001` (default in the app; editable on screen). On a real phone, use `http://<LAN IP>:5001`.
   Build output goes to `C:\vjmov` because aapt2 fails on long Windows paths.

All clients accept the SOAP base URL as the first argument or the `CONDOR_URL` environment variable.
