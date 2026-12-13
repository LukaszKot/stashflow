using Microsoft.EntityFrameworkCore;

using Stashflow.Messaging.Inbox;
using Stashflow.Messaging.Outbox;

namespace Stashflow.Messaging;

public static class MessagingModelBuilderExtensions
{
    public static ModelBuilder ApplyOutbox(this ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());

    public static ModelBuilder ApplyInbox(this ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
}
