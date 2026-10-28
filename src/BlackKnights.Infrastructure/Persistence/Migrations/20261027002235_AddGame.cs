using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlackKnights.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGame : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "matches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    mode = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    player0id = table.Column<Guid>(type: "uuid", nullable: false),
                    player1id = table.Column<Guid>(type: "uuid", nullable: false),
                    knight0id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    knight1id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    winner_index = table.Column<int>(type: "integer", nullable: true),
                    end_reason = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    rounds = table.Column<int>(type: "integer", nullable: false),
                    started_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ended_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    player0rating_before = table.Column<int>(type: "integer", nullable: true),
                    player0rating_after = table.Column<int>(type: "integer", nullable: true),
                    player1rating_before = table.Column<int>(type: "integer", nullable: true),
                    player1rating_after = table.Column<int>(type: "integer", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_matches", x => x.id);
                    table.ForeignKey(
                        name: "fk_matches_users_player0id",
                        column: x => x.player0id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_matches_users_player1id",
                        column: x => x.player1id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "player_profiles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rating = table.Column<double>(type: "double precision", nullable: false),
                    rating_deviation = table.Column<double>(type: "double precision", nullable: false),
                    volatility = table.Column<double>(type: "double precision", nullable: false),
                    ranked_wins = table.Column<int>(type: "integer", nullable: false),
                    ranked_losses = table.Column<int>(type: "integer", nullable: false),
                    ranked_draws = table.Column<int>(type: "integer", nullable: false),
                    matches_played = table.Column<int>(type: "integer", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_player_profiles", x => x.id);
                    table.ForeignKey(
                        name: "fk_player_profiles_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "match_replays",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    match_id = table.Column<Guid>(type: "uuid", nullable: false),
                    data = table.Column<byte[]>(type: "bytea", nullable: false),
                    expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_match_replays", x => x.id);
                    table.ForeignKey(
                        name: "fk_match_replays_matches_match_id",
                        column: x => x.match_id,
                        principalTable: "matches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_match_replays_expires_at_utc",
                table: "match_replays",
                column: "expires_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_match_replays_match_id",
                table: "match_replays",
                column: "match_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_matches_player0id_ended_at_utc",
                table: "matches",
                columns: new[] { "player0id", "ended_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_matches_player1id_ended_at_utc",
                table: "matches",
                columns: new[] { "player1id", "ended_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_player_profiles_user_id",
                table: "player_profiles",
                column: "user_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "match_replays");

            migrationBuilder.DropTable(
                name: "player_profiles");

            migrationBuilder.DropTable(
                name: "matches");
        }
    }
}
