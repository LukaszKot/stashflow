namespace Stashflow.SharedKernel.Messaging;

public interface IIntegrationMessage
{
    static abstract string MessageType { get; }

    static abstract int SchemaVersion { get; }
}
