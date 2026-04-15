/*
* FILE : ApplicationDbContext.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file defines the ApplicationDbContext class, which is the Entity Framework Core database context for the application.
* Pretty much all database interactions go through this class. It defines DbSet properties for each model (User, Residence, Room, Category, Item, AuditLog) which represent the tables in the database.
*/


using System;
using Microsoft.EntityFrameworkCore;
using inventory_cataloguing_system.Models;
using inventory_cataloguing_system.Constants;

namespace inventory_cataloguing_system.Database
{
    public class ApplicationDbContext : DbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<Residence> Residences { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Item> Items { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }

        /*
         * FUNCTION : ApplicationDbContext()
         * DESCRIPTION : Constructor that passes options (connection string, provider)
         *               to the base DbContext. Options are registered in Program.cs.
         * PARAMETERS :
         *   DbContextOptions<ApplicationDbContext> options - EF Core options from DI
         * RETURNS : n/a
         */
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
            return;
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // USERS
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(u => u.UserId);                                                                       // primary key
                entity.HasIndex(u => u.Email).IsUnique();                                                           // unique index on email for fast lookups and to enforce uniqueness
                entity.Property(u => u.CreatedAt).HasDefaultValueSql("GETUTCDATE()");                               // default value of current UTC date/time for CreatedAt
                entity.Property(u => u.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");                               // default value of current UTC date/time for UpdatedAt
                entity.Property(u => u.Role).HasDefaultValue(AppConstants.ROLE_USER);                               // default role is "User"
                entity.Property(u => u.IsLocked).HasDefaultValue(false);                                            // accounts start unlocked
                entity.Property(u => u.FailedLoginAttempts).HasDefaultValue(0);                                     // no failed attempts initially
            });

            // RESIDENCES
            modelBuilder.Entity<Residence>(entity =>
            {
                entity.HasKey(r => r.ResidenceId);
                entity.Property(r => r.IsDeleted).HasDefaultValue(AppConstants.NOT_DELETED);                        // default value of false for IsDeleted (soft delete flag)
                entity.Property(r => r.Country).HasDefaultValue(AppConstants.DEFAULT_COUNTRY);                      // default value of "Canada" for Country
                entity.Property(r => r.CreatedAt).HasDefaultValueSql("GETUTCDATE()");                               // default value of current UTC date/time for CreatedAt
                entity.Property(r => r.SquareFootage).HasColumnType("decimal(10,2)");                               // SquareFootage stored as decimal with 2 decimal places

                // User -> Residences
                entity.HasOne(r => r.User)                                                                          // many residences can belong to one user
                      .WithMany(u => u.Residences)                                                                  // one user can have many residences
                      .HasForeignKey(r => r.UserId)                                                                 // foreign key in Residences table
                      .OnDelete(DeleteBehavior.Cascade);                                                            // if a user is deleted, delete all their residences (and cascade to rooms/items)
            });

            // ROOMS
            modelBuilder.Entity<Room>(entity =>
            {
                entity.HasKey(r => r.RoomId);                                                                       // primary key
                entity.Property(r => r.IsDeleted).HasDefaultValue(AppConstants.NOT_DELETED);                        // default value of false for IsDeleted (soft delete flag)
                entity.Property(r => r.CreatedAt).HasDefaultValueSql("GETUTCDATE()");                               // default value of current UTC date/time for CreatedAt

                // Residence -> Rooms
                entity.HasOne(r => r.Residence)                                                                     // many rooms can belong to one residence
                      .WithMany(res => res.Rooms)                                                                   // one residence can have many rooms
                      .HasForeignKey(r => r.ResidenceId)                                                            // foreign key in Rooms table
                      .OnDelete(DeleteBehavior.Cascade);                                                            // if a residence is deleted, delete all its rooms
            });

            // CATEGORIES
            modelBuilder.Entity<Category>(entity =>
            {
                entity.HasKey(c => c.CategoryId);                                                                   // primary key
            });

            // ITEMS
            modelBuilder.Entity<Item>(entity =>
            {
                entity.HasKey(i => i.ItemId);
                entity.Property(i => i.IsDeleted).HasDefaultValue(AppConstants.NOT_DELETED);                        // default value of false for IsDeleted (soft delete flag)
                entity.Property(i => i.CreatedAt).HasDefaultValueSql("GETUTCDATE()");                               // default value of current UTC date/time for CreatedAt
                entity.Property(i => i.PurchasePrice).HasColumnType("decimal(18,2)");                               // PurchasePrice stored as decimal with 2 decimal places
                entity.Property(i => i.EstimatedValue).HasColumnType("decimal(18,2)");                              // EstimatedValue stored as decimal with 2 decimal places

                // Room -> Items
                entity.HasOne(i => i.Room)                                                                          // many items can be in one room
                      .WithMany(r => r.Items)                                                                       // one room can have many items
                      .HasForeignKey(i => i.RoomId)                                                                 // foreign key in Items table
                      .OnDelete(DeleteBehavior.Cascade);                                                            // if a room is deleted, delete all items in that room

                // Category -> Items
                entity.HasOne(i => i.Category)                                                                      // many items can belong to one category
                      .WithMany(c => c.Items)                                                                       // one category can have many items
                      .HasForeignKey(i => i.CategoryId)                                                             // foreign key in Items table
                      .OnDelete(DeleteBehavior.SetNull);                                                            // if a category is deleted, set the CategoryId in Items to null (don't delete items)
            });

            // AUDITLOGS
            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.HasKey(a => a.AuditId);                                                                      // primary key
                entity.Property(a => a.OccurredAt).HasDefaultValueSql("GETUTCDATE()")                               // default value of current UTC date/time for OccurredAt
                      .ValueGeneratedOnAdd();                                                                       // value generated on add (insert)

                // User -> AuditLogs
                entity.HasOne(a => a.User)                                                                          // user can have many audit logs
                      .WithMany(u => u.AuditLogs)                                                                   // one audit log belongs to one user
                      .HasForeignKey(a => a.UserId)                                                                 // foreign key in AuditLogs table
                      .OnDelete(DeleteBehavior.Restrict);                                                           // if a user is deleted, restrict deletion if they have audit logs (to preserve audit history and prevent orphaned logs with null UserId)
            });

            return;
        }
    }
}