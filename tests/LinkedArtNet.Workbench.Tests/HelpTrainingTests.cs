using System.Net;
using Xunit;

namespace LinkedArtNet.Workbench.Tests;

/// <summary>
/// The learner's guide to the training catalogue in Help: a learner has a workbench and no copy of the repository, so the guide's
/// pages, the catalogue and its answers come from the workbench itself (the owner, 2026-12-24).
/// </summary>
[Collection("workbench")]
public class HelpTrainingTests(WorkbenchFixture wb)
{
    [Fact]
    public async Task The_guide_its_steps_and_the_catalogue_are_in_help_for_anyone()
    {
        var anyone = wb.Factory.CreateClient(new() { AllowAutoRedirect = false });
        Assert.Contains("href=\"/help/training\"", await anyone.GetStringAsync("/help"));

        var top = await anyone.GetStringAsync("/help/training");
        Assert.Contains("Learning the workbench on the training catalogue", top);
        // the pages name each other and the files as the repository holds them; here they are pages and downloads
        Assert.Contains("href=\"/help/training/01-a-project-from-a-file\"", top);
        Assert.Contains("href=\"/help/training/history\"", top);
        Assert.Contains("href=\"/help/training/files/library.marcxml\"", top);
        Assert.Contains("href=\"/help/training/files/key.json\"", top);
        Assert.Contains("href=\"/help/training/files/archive.ead.xml\"", top);
        Assert.Contains("<ead>", await anyone.GetStringAsync("/help/training/files/archive.ead.xml"));
        Assert.DoesNotContain(".md\"", top);

        foreach (var step in new[] { "01-a-project-from-a-file", "04-the-desk", "08-the-archive", "09-the-photographs", "history" })
        {
            var page = await anyone.GetStringAsync("/help/training/" + step);
            Assert.Contains("href=\"/help/training\"", page);
            Assert.DoesNotContain(".md\"", page);
            Assert.DoesNotContain(".md#", page);
        }
        Assert.Contains("href=\"/help#", await anyone.GetStringAsync("/help/training/04-the-desk"));   // the workbench guide's own section on the desk

        // a step's pictures are served beside it
        Assert.Contains("src=\"/help/training/img/04-card-top.png\"", await anyone.GetStringAsync("/help/training/04-the-desk"));
        using var picture = await anyone.GetAsync("/help/training/img/04-card-top.png");
        Assert.Equal((HttpStatusCode.OK, "image/png"), (picture.StatusCode, picture.Content.Headers.ContentType?.MediaType));
        Assert.Null(picture.Content.Headers.ContentDisposition);

        // the catalogue comes as a file to keep
        using var file = await anyone.GetAsync("/help/training/files/library.marcxml");
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("library.marcxml", file.Content.Headers.ContentDisposition?.FileNameStar ?? file.Content.Headers.ContentDisposition?.FileName);
        var xml = await file.Content.ReadAsStringAsync();
        Assert.Contains("<record", xml);
        using var key = System.Text.Json.JsonDocument.Parse(await anyone.GetStringAsync("/help/training/files/key.json"));

        Assert.Equal(HttpStatusCode.NotFound, (await anyone.GetAsync("/help/training/no-such-step")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anyone.GetAsync("/help/training/files/nothing.xml")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anyone.GetAsync("/help/training/other/library.marcxml")).StatusCode);
    }
}
