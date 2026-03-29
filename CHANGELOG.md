# CHANGELOG

## Implementovaná funkcionalita

- parsování argumentů `-i`, `-t`, `-u`, `-w`, `-h` a `--help`
- výpis aktivních síťových rozhraní při použití samotného `-i`
- TCP scan pomocí raw SYN packetů
- UDP scan pomocí běžných UDP socketů
- podpora IPv4 i IPv6
- podpora hostname, který se může přeložit na více IP adres
- výstup ve formátu `ip port protocol state`
- zpracování signálů `SIGINT` a `SIGTERM`
- automatické testy pro parser, host resolver, target builder, formatter a writer
- build a testování přes `Makefile`

## Známá omezení

- výsledek UDP scanu závisí na chování cílového systému a jeho síťového stacku
- scanner je určený pro Linuxové referenční prostředí použité v předmětu
- TCP raw scan vyžaduje spuštění s vyššími právy
