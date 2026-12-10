namespace Stashflow.Messaging.Tests.TestModule;

public sealed class Widget(Guid id, string name)
{
    public Guid Id { get; private set; } = id;

    public string Name { get; private set; } = name;

    public int Steps { get; private set; }

    public bool Finished { get; private set; }

    public void CompleteStep()
    {
        if (!Finished)
        {
            Steps++;
        }
    }

    public void Finish() => Finished = true;
}
