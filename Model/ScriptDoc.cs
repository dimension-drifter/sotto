namespace NotchPrompter.Model;

public sealed class ScriptDoc
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Untitled";
    public string Body { get; set; } = "";

    public ScriptDoc Clone() => new()
    {
        Id = Id,
        Name = Name,
        Body = Body
    };
}
