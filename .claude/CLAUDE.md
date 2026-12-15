# Project acquisition sources (workshop lab)

This project runs in a forgd workshop lab, not on a managed company laptop. The enterprise CLAUDE.md is in force. As it allows, this file adds approved acquisition sources for this project only. Everything else in Software Acquisition still applies: pin explicit versions, avoid `latest` and unbounded ranges, and minimize additions.

## Additional Approved Sources

- NuGet packages from the public NuGet gallery (https://api.nuget.org/v3/index.json), restored by `dotnet restore`, `dotnet build` or `dotnet test`. This is the only package source configured for this repo.
- This repository's own working copy, already on disk. It is a pinned copy of NimblePros/eShopOnWeb (via forgd-ai/eshop-dotnet); no clone, pull or fetch is needed or approved.

Anything else, including other GitHub repositories, other package feeds, global .NET tools and installers, is not approved for this project: STOP and request guidance.
