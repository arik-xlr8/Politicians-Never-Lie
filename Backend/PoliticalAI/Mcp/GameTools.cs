
using System.ComponentModel;
using ModelContextProtocol.Server;

namespace PoliticalAI.Mcp;

[McpServerToolType]
public class GameTools
{
    [McpServerTool(Name = "get_player_budget")]
    [Description("Returns the current player's fictional party budget.")]
    public static object GetPlayerBudget()
    {
        return new
        {
            playerId = "player_1",
            budget = 12500,
            currency = "PartyCredits",
            isMock = true
        };
    }

    [McpServerTool(Name = "get_player_overall")]
    [Description("Returns the current player's six ideology scores.")]
    public static object GetPlayerOverall()
    {
        return new
        {
            playerId = "player_1",
            communism = 45,
            capitalism = 20,
            liberalism = 35,
            socialism = 70,
            democrat = 85,
            fascist = 5,
            isMock = true
        };
    }

    [McpServerTool(Name = "get_city_intelligence")]
    [Description("Returns public information about a fictional city.")]
    public static object GetCityIntelligence(
        [Description("Name of the city")] string cityName)
    {
        return new
        {
            city = cityName,
            population = 110000,
            knownIdeologies = new
            {
                communism = 15,
                capitalism = 20,
                liberalism = 15,
                socialism = 20,
                democrat = 25,
                fascist = 5
            },
            isMock = true
        };
    }
}
