using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Stashflow.Messaging.Outbox;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(message => message.MessageId);
        builder.Property(message => message.MessageId).ValueGeneratedNever();
        builder.Property(message => message.Type).HasMaxLength(200);
        builder.OwnsMany(message => message.Destinations, destination =>
        {
            destination.ToTable("outbox_message_destinations");
            destination.WithOwner().HasForeignKey(nameof(OutboxMessage.MessageId));
            destination.Property(d => d.Queue).HasMaxLength(100);
            destination.HasKey(nameof(OutboxMessage.MessageId), nameof(OutboxDestination.Queue));
        });
    }
}
