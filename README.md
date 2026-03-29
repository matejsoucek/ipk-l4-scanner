# IPK Project 1: L4 Scanner

## Autor

Matěj Souček

## O projektu

V projektu jsem implementoval jednoduchý L4 scanner pro TCP a UDP porty. Program dostane síťové rozhraní, cílový host a seznam TCP a/nebo UDP portů a pro každý nalezený cíl vypíše stav portu ve formátu:

```text
ip port protocol state
```

Scanner podporuje:

- IPv4 i IPv6
- hostname i přímou IP adresu
- více IP adres vrácených DNS odpovědí
- samostatné i kombinované TCP/UDP skenování
- výpis aktivních rozhraní přes samotné `-i`

## Návrh programu

Program jsem rozdělil do několika menších částí, aby hlavní tok v `Program.cs` zůstal co nejčitelnější:

- `ArgumentParser` řeší načtení a validaci argumentů
- `InterfaceService` zjišťuje aktivní rozhraní a jejich adresy
- `HostResolver` převádí host na jednu nebo více IP adres
- `ScanTargetBuilder` připravuje konkrétní kombinace adres, portů a protokolů
- `TcpScanner` a `UdpScanner` provádějí samotné skenování
- `OutputFormatter` a `OutputWriter` se starají o přesný výstup

Tahle struktura mi přišla praktičtější než držet všechnu logiku v jednom větším souboru.

## Finální implementace a důležitá rozhodnutí

### TCP

TCP část je ve finální verzi implementovaná jako SYN scan, protože to přímo odpovídá zadání.
Scanner:

- vytvoří raw TCP socket
- ručně sestaví TCP SYN packet
- odešle pouze SYN
- čeká na odpověď
- `SYN+ACK` vyhodnotí jako `open`
- `RST` vyhodnotí jako `closed`
- při timeoutu pošle ještě druhý SYN
- až po druhém timeoutu vrátí `filtered`

Pro IPv4 i IPv6 si program sám počítá TCP checksum přes pseudo-header.

### UDP

UDP část jsem nechal jednodušší přes běžný UDP socket. V praxi to vyšlo jako nejstabilnější řešení a zároveň to odpovídá požadovanému chování:

- `ConnectionRefused` znamená `closed`
- timeout bez odpovědi znamená `open`

### Vývoj a změna přístupu

Během vývoje jsem zkoušel i variantu založenou na packet capture. Ta se sice částečně chovala rozumně v development prostředí, ale v referenční VM přinášela zbytečné komplikace:

- citlivější běh pod `sudo`
- závislost na capture knihovnách
- komplikace při publishi a spuštění výsledné aplikace

Kvůli tomu jsem packet capture cestu opustil a scanner zjednodušil tak, aby šel spolehlivě buildit a spouštět v referenční VM. TCP část jsem pak dorovnal zpět na raw SYN scan, aby finální verze odpovídala zadání i praktickému běhu ve VM.

### Volba lokální adresy

Pro každý cíl používám první adresu správné rodiny z vybraného rozhraní. Na tenhle projekt to stačí a chování je díky tomu jednoduché a předvídatelné.

### Více IP adres pro jeden host

Pokud DNS vrátí více IP adres, scanner vytvoří target pro každou unikátní adresu. To je důležité například pro `localhost`, který se v testech překládal na `127.0.0.1` i `::1`.

### Signály

Scanner reaguje na `SIGINT` i `SIGTERM`. Místo tvrdého ukončení si jen nastaví stop flag a korektně skončí po dokončení rozpracované části.

## Build a spuštění

Použitý Nix dev shell:

```bash
make NixDevShellName
```

Očekávaný výstup:

```text
csharp
```

Build:

```bash
make
```

Automatické testy:

```bash
make test
```

Výpis rozhraní:

```bash
./ipk-L4-scan -i
```

Help:

```bash
./ipk-L4-scan -h
./ipk-L4-scan --help
```

Příklad spuštění:

```bash
sudo ./ipk-L4-scan -i lo -t 21,22 -u 22,21 localhost
```

## Testování

### Co a proč jsem testoval

Zaměřil jsem se hlavně na:

- parser argumentů, protože je vstupní bod celé aplikace
- generování scan targetů pro IPv4 a IPv6
- formát výstupu, protože zadání vyžaduje přesný `stdout`
- build a spuštění v referenčním prostředí
- ruční TCP a UDP testy na loopbacku
- chování pro IPv4, IPv6 i hostname s více adresami

### Automatické testy

Automatické testy jsou napsané pro:

- `ArgumentParser`
- `HostResolver`
- `ScanTargetBuilder`
- `OutputFormatter`
- `OutputWriter`

Spouštění:

```bash
make test
```

Výsledek:

```text
Passed!  - Failed: 0, Passed: 15, Skipped: 0, Total: 15
```

### Ruční testy

Ve VM jsem ověřoval například:

```bash
make NixDevShellName
make clean
make
make test
./ipk-L4-scan -h
./ipk-L4-scan --help
./ipk-L4-scan -i
sudo ./ipk-L4-scan -i lo -t 21,22 -u 22,21 localhost
sudo ./ipk-L4-scan -i lo -t 65000 ::1
sudo ./ipk-L4-scan -i lo -u 65000 ::1
```

Otevřený TCP port jsem ověřoval v druhém terminálu ve VM pomocí listeneru:

```bash
nc -l 8080
```

a potom:

```bash
sudo ./ipk-L4-scan -i lo -t 8080 127.0.0.1
```

IPv6 otevřený port jsem ověřoval zvlášť přes `::1`.

### Testovací prostředí

Testování proběhlo v referenčním prostředí z `NESFIT/dev-envs`:

- architektura `x86_64-linux`
- dev shell `csharp`
- ověření i v referenční QEMU VM

Scanner jsem spouštěl s `sudo`, protože raw TCP sockety vyžadují vyšší oprávnění.

### Ukázkové výsledky

Vstup:

```bash
sudo ./ipk-L4-scan -i lo -t 21,22 -u 22,21 localhost
```

Očekávání:

- `localhost` se může přeložit na IPv4 i IPv6
- port `22/tcp` je otevřený
- port `21/tcp` je zavřený
- oba UDP porty jsou zavřené

Skutečný výstup:

```text
::1 21 tcp closed
::1 22 tcp open
::1 22 udp closed
::1 21 udp closed
127.0.0.1 21 tcp closed
127.0.0.1 22 tcp open
127.0.0.1 22 udp closed
127.0.0.1 21 udp closed
```

Další ověřený případ:

Vstup:

```bash
sudo ./ipk-L4-scan -i lo -t 8080 127.0.0.1
```

Očekávání:

- na `127.0.0.1:8080` běží listener
- port musí být vyhodnocen jako `open`

Skutečný výstup:

```text
127.0.0.1 8080 tcp open
```

## Známá omezení

- výsledek UDP scanu vždy závisí na chování cílového systému a jeho síťového stacku
- scanner je navržený pro Linuxové referenční prostředí použité v předmětu
- TCP raw scan vyžaduje spuštění s vyššími právy

## Zdroje

- zadání projektu: [IPK Project 1 - OMEGA: L4 Scanner](https://git.fit.vutbr.cz/NESFIT/IPK-Project1)
- referenční prostředí: [NESFIT/dev-envs](https://git.fit.vutbr.cz/NESFIT/dev-envs)
- TCP specifikace: [RFC 793 - Transmission Control Protocol](https://datatracker.ietf.org/doc/html/rfc793)
- UDP specifikace: [RFC 768 - User Datagram Protocol](https://datatracker.ietf.org/doc/html/rfc768)
- .NET socket API: [Sockets in .NET - Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/sockets/sockets-overview)
- testovací framework: [Getting Started with xUnit.net v2](https://xunit.net/docs/getting-started/v2/getting-started)
