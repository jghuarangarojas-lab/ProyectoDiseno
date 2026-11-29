# CI con matriz por microservicio

Usa el script `build-and-test.ps1` (Windows) o crea uno equivalente para compilar y testear cada microservicio con su `.sln` de forma independiente por matriz. El script descubre los proyectos `*Tests.csproj` directamente, porque algunas soluciones no los incluyen.

Microservicios y soluciones:
- ms-auth: ms-auth.sln
- ms-inventory: MsInventory.sln
- ms-iot-monitoring: Iot.sln
- ms-irrigation: Irrigation.sln
- ms-commercial: MsCommercial.sln
- ms-delivery: MsDelivery.sln
- ms-services: MsServices.sln

El gateway (`backend/api-gateway/ApiGateway.csproj`) se compila por separado porque no tiene solución propia.

Uso:

```powershell
pwsh ./scripts/build-and-test.ps1
pwsh ./scripts/build-and-test.ps1 -SkipRestore
pwsh ./scripts/build-and-test.ps1 -SkipTests
```

El script termina con código de salida 1 si cualquier restore, build o test falla.
