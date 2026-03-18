using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.EntityFramework;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity;
using System.Diagnostics;
using System.Windows.Controls;

namespace Volley_Hub.DB
{
    [DbConfigurationType(typeof(OracleDbConfiguration))]
    public class AppDbContext : DbContext
    {
        public AppDbContext() : base("name=OracleConnection") { }

        public DbSet<User> Users { get; set; }
        public DbSet<Advert> Adverts { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<AdvertParticipant> AdvertParticipants { get; set; }
        public DbSet<AdvertSubscriber> AdvertSubscribers { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("VOLLEYHUB_APP");

            // Для User
            modelBuilder.Entity<User>()
                .ToTable("USERS")
                .HasKey(u => u.Id);

            modelBuilder.Entity<User>()
                .Property(u => u.Id)
                .HasColumnName("ID")
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<User>()
                .Property(u => u.Name)
                .HasColumnName("NAME")
                .HasMaxLength(200)
                .IsRequired();

            modelBuilder.Entity<User>()
                .Property(u => u.Email)
                .HasColumnName("EMAIL")
                .HasMaxLength(200)
                .IsRequired();

            modelBuilder.Entity<User>()
                .Property(u => u.Phone)
                .HasColumnName("PHONE")
                .HasMaxLength(40)
                .IsOptional();

            modelBuilder.Entity<User>()
                .Property(u => u.GameLevel)
                .HasColumnName("GAMELEVEL")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<User>()
                .Property(u => u.Password)
                .HasColumnName("PASSWORD")
                .HasMaxLength(200)
                .IsRequired();

            modelBuilder.Entity<User>()
                .Property(u => u.Language)
                .HasColumnName("LANGUAGE")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<User>()
                .Property(u => u.Theme)
                .HasColumnName("THEME")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<User>()
                .Property(u => u.IsBlocked)
                .HasColumnName("ISBLOCKED")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<User>()
                .Property(u => u.CreatedDate)
                .HasColumnName("CREATEDDATE")
                .IsRequired();

            // Добавляем свойство Role
            modelBuilder.Entity<User>()
                .Property(u => u.Role)
                .HasColumnName("ROLE")
                .HasColumnType("NUMBER")
                .IsRequired();

            // Для Advert
            modelBuilder.Entity<Advert>()
                .ToTable("ADVERTS")
                .HasKey(a => a.Id);

            modelBuilder.Entity<Advert>()
                .Property(a => a.Id)
                .HasColumnName("ID")
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<Advert>()
                .Property(a => a.Address)
                .HasColumnName("ADDRESS")
                .HasMaxLength(400)
                .IsRequired();

            modelBuilder.Entity<Advert>()
                .Property(a => a.EventDate)
                .HasColumnName("EVENTDATE")
                .IsRequired();

            modelBuilder.Entity<Advert>()
                .Property(a => a.StartTime)
                .HasColumnName("STARTTIME")
                .IsRequired();

            modelBuilder.Entity<Advert>()
                .Property(a => a.EndTime)
                .HasColumnName("ENDTIME")
                .IsRequired();

            modelBuilder.Entity<Advert>()
                .Property(a => a.GameLevel)
                .HasColumnName("GAMELEVEL")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<Advert>()
                .Property(a => a.Cost)
                .HasColumnName("COST")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<Advert>()
                .Property(a => a.PeopleCount)
                .HasColumnName("PEOPLECOUNT")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<Advert>()
                .Property(a => a.Description)
                .HasColumnName("DESCRIPTION")
                .IsOptional();

            modelBuilder.Entity<Advert>()
                .Property(a => a.UserId)
                .HasColumnName("USERID")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<Advert>()
                .Property(a => a.CreatedDate)
                .HasColumnName("CREATEDDATE")
                .IsRequired();

            modelBuilder.Entity<Advert>()
                .Property(a => a.TwoHourNotificationSent)
                .HasColumnName("TWOHOURNOTIFICATIONSENT")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<Advert>()
                .Property(a => a.Status)
                .HasColumnName("STATUS")
                .HasColumnType("NUMBER")
                .IsRequired();

            // Связи для Advert
            modelBuilder.Entity<Advert>()
                .HasRequired(a => a.User)
                .WithMany(u => u.Adverts)
                .HasForeignKey(a => a.UserId)
                .WillCascadeOnDelete(false);

            // Для Notification
            modelBuilder.Entity<Notification>()
                .ToTable("NOTIFICATIONS")
                .HasKey(n => n.Id);

            modelBuilder.Entity<Notification>()
                .Property(n => n.Id)
                .HasColumnName("ID")
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<Notification>()
                .Property(n => n.Text)
                .HasColumnName("TEXT")
                .HasMaxLength(1000)
                .IsRequired();

            modelBuilder.Entity<Notification>()
                .Property(n => n.CreatedDate)
                .HasColumnName("CREATEDDATE")
                .IsRequired();

            modelBuilder.Entity<Notification>()
                .Property(n => n.UserId)
                .HasColumnName("USERID")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<Notification>()
                .Property(n => n.IsRead)
                .HasColumnName("ISREAD")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<Notification>()
                .Property(n => n.NotificationType)
                .HasColumnName("NOTIFICATIONTYPE")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<Notification>()
                .Property(n => n.RelatedAdvertId)
                .HasColumnName("RELATEDADVERTID")
                .HasColumnType("NUMBER")
                .IsOptional();

            // Связи для Notification
            modelBuilder.Entity<Notification>()
                .HasRequired(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .WillCascadeOnDelete(false);

            modelBuilder.Entity<Notification>()
                .HasOptional(n => n.RelatedAdvert)
                .WithMany()
                .HasForeignKey(n => n.RelatedAdvertId)
                .WillCascadeOnDelete(false);

            // Для AdvertParticipant
            modelBuilder.Entity<AdvertParticipant>()
                .ToTable("ADVERTPARTICIPANTS")
                .HasKey(ap => ap.Id);

            modelBuilder.Entity<AdvertParticipant>()
                .Property(ap => ap.Id)
                .HasColumnName("ID")
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<AdvertParticipant>()
                .Property(ap => ap.AdvertId)
                .HasColumnName("ADVERTID")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<AdvertParticipant>()
                .Property(ap => ap.UserId)
                .HasColumnName("USERID")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<AdvertParticipant>()
                .Property(ap => ap.JoinStatus)
                .HasColumnName("JOINSTATUS")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<AdvertParticipant>()
                .Property(ap => ap.JoinedDate)
                .HasColumnName("JOINEDDATE")
                .IsRequired();

            // Для AdvertSubscriber
            modelBuilder.Entity<AdvertSubscriber>()
                .ToTable("ADVERTSUBSCRIBERS")
                .HasKey(asub => asub.Id);

            modelBuilder.Entity<AdvertSubscriber>()
                .Property(asub => asub.Id)
                .HasColumnName("ID")
                .HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            modelBuilder.Entity<AdvertSubscriber>()
                .Property(asub => asub.AdvertId)
                .HasColumnName("ADVERTID")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<AdvertSubscriber>()
                .Property(asub => asub.UserId)
                .HasColumnName("USERID")
                .HasColumnType("NUMBER")
                .IsRequired();

            modelBuilder.Entity<AdvertSubscriber>()
                .Property(asub => asub.SubscribedDate)
                .HasColumnName("SUBSCRIBEDDATE")
                .IsRequired();

            // Связи
            modelBuilder.Entity<AdvertParticipant>()
                .HasRequired(ap => ap.Advert)
                .WithMany(a => a.Participants)
                .HasForeignKey(ap => ap.AdvertId)
                .WillCascadeOnDelete(false);

            modelBuilder.Entity<AdvertParticipant>()
                .HasRequired(ap => ap.User)
                .WithMany(u => u.AdvertParticipants)
                .HasForeignKey(ap => ap.UserId)
                .WillCascadeOnDelete(false);

            modelBuilder.Entity<AdvertSubscriber>()
                .HasRequired(asub => asub.Advert)
                .WithMany(a => a.Subscribers)
                .HasForeignKey(asub => asub.AdvertId)
                .WillCascadeOnDelete(false);

            modelBuilder.Entity<AdvertSubscriber>()
                .HasRequired(asub => asub.User)
                .WithMany(u => u.AdvertSubscribers)
                .HasForeignKey(asub => asub.UserId)
                .WillCascadeOnDelete(false);

            // Игнорируем свойства, которых нет в БД
            modelBuilder.Entity<User>().Ignore(u => u.SavedFilters);
            modelBuilder.Entity<Advert>().Ignore(a => a.StartTimeSpan);
            modelBuilder.Entity<Advert>().Ignore(a => a.EndTimeSpan);
            modelBuilder.Entity<Advert>().Ignore(a => a.Date);
            modelBuilder.Entity<Advert>().Ignore(a => a.ParticipatingUserIds);
            modelBuilder.Entity<Advert>().Ignore(a => a.ParticipantsCount);
            modelBuilder.Entity<Advert>().Ignore(a => a.SubscribedUserIds);
            modelBuilder.Entity<Advert>().Ignore(a => a.StartTimeAsTimeSpan);
            modelBuilder.Entity<Advert>().Ignore(a => a.EndTimeAsTimeSpan);
            modelBuilder.Entity<Advert>().Ignore(a => a.EventDateTime);

            base.OnModelCreating(modelBuilder);
        }
    }

    // Конфигурация Oracle
    public class OracleDbConfiguration : DbConfiguration
    {
        public OracleDbConfiguration()
        {
            SetProviderServices("Oracle.ManagedDataAccess.Client",
                Oracle.ManagedDataAccess.EntityFramework.EFOracleProviderServices.Instance);
            SetDefaultConnectionFactory(new OracleConnectionFactory());
        }
    }
}