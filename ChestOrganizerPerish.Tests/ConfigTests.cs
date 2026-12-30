using Xunit;

namespace ChestOrganizerPerish.Tests;

public class ConfigTests {
    private readonly TestGame game = new();

    private Config Load(string? json = null) {
        if (json != null) game.Files[Config.FileName] = json;
        return Config.Load(game.Api, game.Logger);
    }

    [Fact]
    public void Missing_CreatesFileWithDefaults() {
        var config = Load();
        Assert.True(config.BestPreservingFirst);
        Assert.True(config.RememberManualOrder);
        Assert.Contains("storagevessel-*", game.Files[Config.FileName]);
    }

    [Fact]
    public void FileFromBeforeASetting_GetsItsDefault() {
        var config = Load("{ \"BestPreservingFirst\": false }");
        Assert.False(config.BestPreservingFirst);
        Assert.True(config.RememberManualOrder);
        Assert.Equal(new Config().ContainerOrder, config.ContainerOrder);
    }

    [Fact]
    public void ContainerOrder_ReplacesDefaults() {
        Assert.Equal(new[] { "chest-*" }, Load("{ \"ContainerOrder\": [\"chest-*\"] }").ContainerOrder);
    }

    [Fact]
    public void Malformed_UsesDefaults_ReportsIt_AndKeepsTheFile() {
        const string json = "{ \"BestPreservingFirst\": fal";
        Assert.True(Load(json).BestPreservingFirst);
        Assert.True(game.Errors > 0);
        Assert.Equal(json, game.Files[Config.FileName]);
    }
}
