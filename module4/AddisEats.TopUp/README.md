# AddisEats.TopUp

A .NET 9 console application that processes five TeleBirr top-ups.

For every top-up, the program captures a customer name, network, and ETB amount. It rejects invalid, non-positive, and over-limit amounts. It applies network bonuses and adds an extra 20 ETB to top-ups of 1,000 ETB or more, then prints aligned customer rows and a grand total.

## Run

```powershell
dotnet run --project .\AddisEats.TopUp\AddisEats.TopUp.csproj
