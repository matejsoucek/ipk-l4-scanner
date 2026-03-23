PROJECT = ipk-L4-scan.csproj
CONFIG = Release
OUTPUT = build

.PHONY: all build run test clean

all: build

build:
	dotnet publish $(PROJECT) -c $(CONFIG) -o $(OUTPUT)

run:
	dotnet run --project $(PROJECT)

test:
	dotnet test ./ipk-L4-scan.Tests/ipk-L4-scan.Tests.csproj

clean:
	dotnet clean $(PROJECT)
	rm -rf bin obj $(OUTPUT)
