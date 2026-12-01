
# Rutas de los archivos
$archivoTRX = Join-Path $PSScriptRoot "Resultados\ResultadosSelenium.trx"
$carpetaSalida = Join-Path $PSScriptRoot "Resultados\InformeHTML"
$archivoHTML = Join-Path $carpetaSalida "index.html"

# Verificar que existe el archivo de resultados
if (!(Test-Path $archivoTRX)) {
    Write-Host "No se encontro el archivo TRX." -ForegroundColor Red
    exit
}

# Leer los resultados XML
[xml]$trx = Get-Content $archivoTRX

$pruebas = $trx.TestRun.Results.UnitTestResult

$total = @($pruebas).Count
$aprobadas = @($pruebas | Where-Object { $_.outcome -eq "Passed" }).Count
$fallidas = @($pruebas | Where-Object { $_.outcome -eq "Failed" }).Count
$omitidas = $total - $aprobadas - $fallidas

# Crear las filas de la tabla
$filas = foreach ($prueba in $pruebas) {
    $estado = $prueba.outcome

    $color = if ($estado -eq "Passed") {
        "#198754"
    } elseif ($estado -eq "Failed") {
        "#dc3545"
    } else {
        "#6c757d"
    }

    $duracion = $prueba.duration

    "<tr><td>$($prueba.testName)</td><td style='color:$color;font-weight:bold'>$estado</td><td>$duracion</td></tr>"
}

# Construir el informe HTML
$html = @"
<!DOCTYPE html>
<html lang="es">
<head>
<meta charset="UTF-8">
<title>Informe de pruebas Selenium</title>
<style>
body { font-family: Arial; margin: 40px; background: #f4f6f9; color: #333; }
h1 { color: #243b53; }
.resumen { display: flex; gap: 15px; margin: 25px 0; }
.tarjeta { background: white; padding: 20px; border-radius: 8px; flex: 1; text-align: center; }
.numero { font-size: 30px; font-weight: bold; }
table { width: 100%; border-collapse: collapse; background: white; }
th, td { padding: 14px; border: 1px solid #ddd; text-align: left; }
th { background: #243b53; color: white; }
</style>
</head>
<body>
<h1>Informe de pruebas automatizadas - Selenium</h1>
<p>Proyecto: GestionEstudiantes</p>
<p>Framework: MSTest | Automatizacion: Selenium WebDriver</p>

<div class="resumen">
<div class="tarjeta">Total de pruebas<div class="numero">$total</div></div>
<div class="tarjeta">Aprobadas<div class="numero" style="color:green">$aprobadas</div></div>
<div class="tarjeta">Fallidas<div class="numero" style="color:red">$fallidas</div></div>
<div class="tarjeta">Omitidas<div class="numero">$omitidas</div></div>
</div>

<h2>Detalle de las pruebas</h2>
<table>
<tr><th>Nombre de la prueba</th><th>Resultado</th><th>Duracion</th></tr>
$($filas -join "`n")
</table>
</body>
</html>
"@

# Guardar el informe
New-Item -ItemType Directory -Force -Path $carpetaSalida | Out-Null
$html | Set-Content -Path $archivoHTML -Encoding UTF8

Write-Host "Informe HTML generado correctamente:" -ForegroundColor Green
Write-Host $archivoHTML
