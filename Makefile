PROJECT = ipk-L4-scan.csproj
CONFIG = Release
OUTPUT = build
APP = ipk-L4-scan

all: build

.PHONY: all build run test clean NixDevShellName

NixDevShellName:
	@echo csharp

build:
	dotnet publish $(PROJECT) -c $(CONFIG) -o $(OUTPUT)
	printf '#!/usr/bin/env sh\nexec dotnet ./$(OUTPUT)/$(APP).dll "$$@"\n' > $(APP)
	chmod +x $(APP)

run:
	./$(APP)

test:
	dotnet test ./ipk-L4-scan.Tests/ipk-L4-scan.Tests.csproj

clean:
	dotnet clean $(PROJECT)
	rm -rf bin obj $(OUTPUT) $(APP)
