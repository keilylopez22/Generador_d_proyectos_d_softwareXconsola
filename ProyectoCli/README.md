# ProyectoCli — Generador de proyectos de software por consola

## Objetivo del proyecto

Construir una herramienta de línea de comandos instalable como .NET Global Tool que expone comandos para generar proyectos de software a partir de un archivo de configuración con sintaxis propia (`.scf`).

El compilador leerá ese archivo, lo analizará léxica y sintácticamente, validará su semántica y generará como salida:
- La estructura de carpetas y archivos base del proyecto
- Archivos de dependencias según el stack elegido
- Un servicio de arranque configurable con Docker (`Dockerfile` + `docker-compose.yml`)

La herramienta se registra automáticamente en el PATH del sistema al instalarse, quedando disponible como comando global desde cualquier terminal.

El proyecto demuestra creatividad y originalidad en el diseño del DSL, e integra tecnologías modernas como FastAPI, SQLAlchemy, React, Bootstrap 5, ASP.NET Core y Docker.

---

---

## Requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Docker (opcional, para proyectos que usen el stack `docker`)

---

## Compilar y empaquetar

```bash
dotnet pack -c Release -o ./nupkg
```

Genera `nupkg/ProyectoCli.1.0.0.nupkg`.

## Instalar

```bash
dotnet tool install -g --add-source ./nupkg ProyectoCli
```

La herramienta queda registrada en el PATH del sistema como `Shingeki_nK`.

## Actualizar

Incrementa `<Version>` en el `.csproj`, luego:

```bash
dotnet pack -c Release -o ./nupkg
dotnet tool update -g --add-source ./nupkg ProyectoCli
```

## Desinstalar

```bash
dotnet tool uninstall -g ProyectoCli
```

---

## Comandos disponibles

| Comando | Descripción |
|---|---|
| `Shingeki_nK init` | Asistente interactivo que genera un archivo `.scf` |
| `Shingeki_nK build proyecto.scf` | Compila el `.scf` y genera el proyecto |
| `Shingeki_nK build proyecto.scf --output ./mi-app` | Genera el proyecto en un directorio específico |
| `Shingeki_nK check proyecto.scf` | Valida sintaxis y semántica sin generar archivos |
| `Shingeki_nK templates --list` | Lista los stacks disponibles |
| `Shingeki_nK add <tipo> <nombre>` | Agrega un archivo al proyecto según su tipo |

---

## Stacks soportados

| Stack | Tecnologías |
|---|---|
| `fastapi` | Python, FastAPI, SQLAlchemy, Uvicorn |
| `react` | React, Bootstrap 5 |
| `dotnet` | ASP.NET Core |
| `docker` | Dockerfile, docker-compose.yml |

Todos los stacks incluyen generación de `Dockerfile` y `docker-compose.yml` como servicio de arranque.

El sistema es extensible: se pueden agregar nuevos stacks sin modificar el núcleo del compilador.

---

## Sintaxis del archivo `.scf`

El archivo `.scf` es el DSL (Domain Specific Language) propio de esta herramienta.  
Se compone de bloques declarativos con la siguiente estructura:

```
project "NombreDelProyecto" {
    type: fastapi
    version: "1.0"

    dependencies {
        sqlalchemy: "^2.0"
        uvicorn: "latest"
        fastapi: "^0.110"
    }

    structure {
        folder "src" {
            file "main.py"
            file "models.py"
            folder "routes" {
                file "users.py"
            }
        }
        folder "tests" {
            file "test_main.py"
        }
    }

    service {
        port: 8000
        docker: true
    }
}
```

### Palabras clave del DSL

| Palabra clave | Descripción |
|---|---|
| `project` | Bloque raíz, define el nombre del proyecto |
| `type` | Stack a usar (`fastapi`, `react`, `dotnet`, `docker`) |
| `version` | Versión del proyecto |
| `dependencies` | Bloque de dependencias con nombre y versión |
| `structure` | Árbol de carpetas y archivos a generar |
| `folder` | Declara una carpeta |
| `file` | Declara un archivo base |
| `service` | Configuración del servicio de arranque |
| `port` | Puerto en el que corre el servicio |
| `docker` | Activa la generación de Dockerfile y docker-compose |

---

## Fases del compilador

### 1. Lexer
Tokeniza el archivo `.scf` identificando:
- Palabras clave (`project`, `type`, `folder`, `file`, etc.)
- Identificadores y strings entre comillas
- Bloques `{ }`
- Operador de asignación `:`
- Comentarios (ignorados)

### 2. Parser
Aplica una gramática libre de contexto sobre los tokens.  
Construye un AST (Abstract Syntax Tree) que representa la estructura declarativa del archivo.

### 3. Análisis semántico
Valida sobre el AST:
- Que el `type` sea un stack reconocido
- Que los valores de `port` sean numéricos
- Que no haya bloques duplicados
- Que las dependencias tengan formato de versión válido
- Que `docker: true` solo aparezca dentro de `service`

### 4. Generación de código
A partir del AST validado:
- Crea la estructura de carpetas y archivos base
- Inyecta contenido inicial en los archivos según el stack
- Genera `Dockerfile` y `docker-compose.yml` si `docker: true`
- Genera archivos de dependencias (`requirements.txt`, `package.json`, `.csproj`)

### 5. Manejo de errores
Todos los errores reportan línea y columna exacta. Ejemplo:

```
[Error léxico]   línea 4, col 12 — carácter inesperado '@'
[Error sintáctico] línea 9, col 3 — se esperaba '}' pero se encontró 'folder'
[Error semántico]  línea 6, col 10 — tipo 'django' no es un stack válido
```

---

## Flujo de uso típico

```bash
# 1. Crear el archivo de configuración de forma interactiva
Shingeki_nK init

# 2. Validar que el archivo no tiene errores
Shingeki_nK check proyecto.scf

# 3. Generar el proyecto
Shingeki_nK build proyecto.scf --output ./mi-app

# 4. Entrar al proyecto y levantarlo con Docker
cd mi-app
docker-compose up
```

---

## Estructura generada (ejemplo con fastapi)

```
mi-app/
├── src/
│   ├── main.py
│   ├── models.py
│   └── routes/
│       └── users.py
├── tests/
│   └── test_main.py
├── requirements.txt
├── Dockerfile
└── docker-compose.yml
```

---

## Catálogo de Plantillas

El comando `templates` permite explorar los stacks disponibles antes de crear un proyecto.

### Listar todos los stacks

```bash
Shingeki_nK templates --list
```

Muestra una tabla con el nombre, tecnologías, puerto base y descripción de cada plantilla.

### Ver detalles de un stack

```bash
Shingeki_nK templates --info fastapi
Shingeki_nK templates --info react
Shingeki_nK templates --info dotnet
Shingeki_nK templates --info docker
```

Muestra las carpetas y archivos que se generarán, el puerto por defecto y un ejemplo de uso.

### Plantillas disponibles

| Stack | Tecnologías | Puerto |
|---|---|---|
| `fastapi` | Python 3.12, FastAPI, SQLAlchemy, Uvicorn | 8000 |
| `react` | React 18, Bootstrap 5, Node.js | 3000 |
| `dotnet` | ASP.NET Core 8, C#, OpenAPI/Swagger | 5000 |
| `docker` | Docker, docker-compose | 80 |
