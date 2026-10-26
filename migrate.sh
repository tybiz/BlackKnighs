#!/usr/bin/env bash
set -euo pipefail

# Root directory of the repository
ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT_DIR"

PROJECT_PATH="src/BlackKnights.Infrastructure"
STARTUP_PATH="src/BlackKnights.Api"
OUTPUT_DIR="Persistence/Migrations"
CONTEXT="AppDbContext"

usage() {
    cat <<EOF
Usage: ./migrate.sh <command> [options]

Commands:
  add <MigrationName>       Add a new EF Core migration (stored in ${OUTPUT_DIR})
  <MigrationName>           Shorthand for 'add <MigrationName>'
  update [MigrationName]    Apply pending migrations to the database (or target specific migration)
  remove [--force]          Remove the last migration (if not yet applied to database)
  list                      List all migrations and their status
  script [From] [To] [-o]   Generate SQL script from migrations
  help, -h, --help          Show this help message

Examples:
  ./migrate.sh add InitialCreate
  ./migrate.sh InitialCreate
  ./migrate.sh update
  ./migrate.sh remove
  ./migrate.sh list
  ./migrate.sh script -o migrations.sql
EOF
}

# Ensure dotnet-ef local tool is available
ensure_tool() {
    if ! dotnet ef --version &>/dev/null; then
        echo "Restoring local dotnet tools..."
        dotnet tool restore
    fi
}

COMMAND="${1:-}"

if [[ -z "$COMMAND" || "$COMMAND" == "-h" || "$COMMAND" == "--help" || "$COMMAND" == "help" ]]; then
    usage
    exit 0
fi

ensure_tool

case "$COMMAND" in
    add)
        MIGRATION_NAME="${2:-}"
        if [[ -z "$MIGRATION_NAME" ]]; then
            echo "Error: Migration name is required."
            echo "Usage: ./migrate.sh add <MigrationName>"
            exit 1
        fi
        shift 2
        echo "Adding migration '${MIGRATION_NAME}'..."
        dotnet ef migrations add "$MIGRATION_NAME" \
            --project "$PROJECT_PATH" \
            --startup-project "$STARTUP_PATH" \
            --output-dir "$OUTPUT_DIR" \
            --context "$CONTEXT" \
            "$@"
        ;;

    update|up)
        shift 1
        echo "Updating database to latest migration..."
        dotnet ef database update \
            --project "$PROJECT_PATH" \
            --startup-project "$STARTUP_PATH" \
            --context "$CONTEXT" \
            "$@"
        ;;

    remove|rm)
        shift 1
        echo "Removing last migration..."
        dotnet ef migrations remove \
            --project "$PROJECT_PATH" \
            --startup-project "$STARTUP_PATH" \
            --context "$CONTEXT" \
            "$@"
        ;;

    list|ls)
        shift 1
        echo "Listing migrations..."
        dotnet ef migrations list \
            --project "$PROJECT_PATH" \
            --startup-project "$STARTUP_PATH" \
            --context "$CONTEXT" \
            "$@"
        ;;

    script)
        shift 1
        echo "Generating SQL migration script..."
        dotnet ef migrations script \
            --project "$PROJECT_PATH" \
            --startup-project "$STARTUP_PATH" \
            --context "$CONTEXT" \
            "$@"
        ;;

    *)
        # Default behavior: treat argument as migration name to add
        MIGRATION_NAME="$COMMAND"
        shift 1
        echo "Adding migration '${MIGRATION_NAME}'..."
        dotnet ef migrations add "$MIGRATION_NAME" \
            --project "$PROJECT_PATH" \
            --startup-project "$STARTUP_PATH" \
            --output-dir "$OUTPUT_DIR" \
            --context "$CONTEXT" \
            "$@"
        ;;
esac
