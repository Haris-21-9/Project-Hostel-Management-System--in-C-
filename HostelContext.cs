using HostelProject.Models;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace HostelProject.Data
{
    public class HostelContext : DbContext
    {
        public HostelContext(DbContextOptions<HostelContext> options) : base(options) { }

        // DbSets - These will become tables in database
        public DbSet<Student> Students { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<Hostel> Hostels { get; set; }
        public DbSet<Staff> Staff { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Visitor> Visitors { get; set; }
        public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ----- STUDENT Configuration -----
            modelBuilder.Entity<Student>(entity =>
            {
                // Primary Key
                entity.HasKey(e => e.StudentId);

                // Required fields
                entity.Property(e => e.Name).IsRequired();
                entity.Property(e => e.Email).IsRequired();
                entity.Property(e => e.Contact).IsRequired();
                entity.Property(e => e.StudentCode).IsRequired();

                // Max lengths
                entity.Property(e => e.Name).HasMaxLength(100);
                entity.Property(e => e.Email).HasMaxLength(100);
                entity.Property(e => e.Contact).HasMaxLength(15);
                entity.Property(e => e.StudentCode).HasMaxLength(20);
                entity.Property(e => e.Status).HasMaxLength(20);

                // Relationships
                entity.HasOne(e => e.Room)
                      .WithMany(r => r.Students)
                      .HasForeignKey(e => e.RoomId)
                      .OnDelete(DeleteBehavior.SetNull); // If room deleted, student's RoomId becomes null

                // Relationship with User (optional)
                entity.HasOne<Models.User>()
                      .WithOne(u => u.Student)
                      .HasForeignKey<Models.User>(u => u.StudentId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            // ----- ROOM Configuration -----
            modelBuilder.Entity<Room>(entity =>
            {
                entity.HasKey(e => e.RoomId);

                entity.Property(e => e.RoomNumber).IsRequired().HasMaxLength(10);
                entity.Property(e => e.Type).HasMaxLength(20);
                entity.Property(e => e.Status).HasMaxLength(20);
                entity.Property(e => e.Rent).HasColumnType("decimal(18,2)");

                // Room belongs to a Hostel
                entity.HasOne(e => e.Hostel)
                      .WithMany(h => h.Rooms)
                      .HasForeignKey(e => e.HostelId)
                      .OnDelete(DeleteBehavior.Cascade); // If hostel deleted, delete its rooms
            });

            // ----- HOSTEL Configuration -----
            modelBuilder.Entity<Hostel>(entity =>
            {
                entity.HasKey(e => e.HostelId);

                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Location).HasMaxLength(200);
                entity.Property(e => e.Contact).HasMaxLength(15);
            });

            // ----- STAFF Configuration -----
            modelBuilder.Entity<Staff>(entity =>
            {
                entity.HasKey(e => e.StaffId);

                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Role).HasMaxLength(50);
                entity.Property(e => e.Contact).HasMaxLength(15);
                entity.Property(e => e.Email).HasMaxLength(100);

                // Staff can work in a hostel (optional)
                entity.HasOne(e => e.Hostel)
                      .WithMany()
                      .HasForeignKey(e => e.HostelId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            // ----- BOOKING Configuration -----
            modelBuilder.Entity<Booking>(entity =>
            {
                entity.HasKey(e => e.BookingId);

                entity.Property(e => e.BookingDate).IsRequired();
                entity.Property(e => e.Status).HasMaxLength(20);

                // Booking has one Student
                entity.HasOne(e => e.Student)
                      .WithMany(s => s.Bookings)
                      .HasForeignKey(e => e.StudentId)
                      .OnDelete(DeleteBehavior.Cascade); // If student deleted, delete bookings

                // Booking has one Room
                entity.HasOne(e => e.Room)
                      .WithMany(r => r.Bookings)
                      .HasForeignKey(e => e.RoomId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // ----- PAYMENT Configuration -----
            modelBuilder.Entity<Payment>(entity =>
            {
                entity.HasKey(e => e.PaymentId);

                entity.Property(e => e.Amount).IsRequired().HasColumnType("decimal(18,2)");
                entity.Property(e => e.PaymentDate).IsRequired();
                entity.Property(e => e.Status).HasMaxLength(20);
                entity.Property(e => e.Month).HasMaxLength(20);

                // Payment belongs to a Student
                entity.HasOne(e => e.Student)
                      .WithMany(s => s.Payments)
                      .HasForeignKey(e => e.StudentId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // ----- VISITOR Configuration -----
            modelBuilder.Entity<Visitor>(entity =>
            {
                entity.HasKey(e => e.VisitorId);

                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Purpose).HasMaxLength(200);
                entity.Property(e => e.Contact).HasMaxLength(15);
                entity.Property(e => e.VisitDate).IsRequired();

                // Visitor visits a Student
                entity.HasOne(e => e.Student)
                      .WithMany(s => s.Visitors)
                      .HasForeignKey(e => e.StudentId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // ----- USER Configuration -----
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.UserId);

                // Properties
                entity.Property(e => e.Username)
                      .IsRequired()
                      .HasMaxLength(50);

                entity.Property(e => e.Password)
                      .IsRequired()
                      .HasMaxLength(100);

                entity.Property(e => e.Role)
                      .IsRequired()
                      .HasMaxLength(20);

                entity.Property(e => e.Email)
                      .HasMaxLength(100);

                entity.Property(e => e.IsActive)
                      .HasDefaultValue(true);

                entity.Property(e => e.CreatedAt)
                      .HasDefaultValueSql("GETDATE()");

                entity.Property(e => e.LastLogin)
                      .IsRequired(false);

                // Relationships
                entity.HasOne(e => e.Student)
                      .WithMany()
                      .HasForeignKey(e => e.StudentId)
                      .OnDelete(DeleteBehavior.SetNull);

                // Indexes for performance
                entity.HasIndex(e => e.Username).IsUnique();
                entity.HasIndex(e => e.Email);
                entity.HasIndex(e => e.StudentId).IsUnique(); // One user per student
            });

            // Optional: Add some default data
            modelBuilder.Entity<Hostel>().HasData(
                new Hostel
                {
                    HostelId = 1,
                    Name = "University Hostel",
                    Location = "Main Campus",
                    Contact = "0123456789"
                }
            );

            // Optional: Add default admin user - FIXED HERE
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    UserId = 1,
                    Username = "admin",
                    Password = "admin123", // In production, this should be hashed
                    Role = "Admin",
                    Email = "admin@hostel.com",
                    IsActive = true,
                    // CHANGED FROM: CreatedAt = DateTime.Now
                    // TO A STATIC DATE:
                    CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }
            );

            // Add sample students for testing
            modelBuilder.Entity<Student>().HasData(
                new Student
                {
                    StudentId = 1,
                    Name = "John Smith",
                    Email = "john.smith@university.edu",
                    Contact = "03123456789",
                    StudentCode = "STU001",
                    Status = "Active",
                    RoomId = null
                },
                new Student
                {
                    StudentId = 2,
                    Name = "Sarah Johnson",
                    Email = "sarah.johnson@university.edu",
                    Contact = "03234567890",
                    StudentCode = "STU002",
                    Status = "Active",
                    RoomId = null
                },
                new Student
                {
                    StudentId = 3,
                    Name = "Michael Chen",
                    Email = "michael.chen@university.edu",
                    Contact = "03345678901",
                    StudentCode = "STU003",
                    Status = "Active",
                    RoomId = null
                },
                new Student
                {
                    StudentId = 4,
                    Name = "Haris Javed",
                    Email = "203119@students.au.edu.pk",
                    Contact = "03123456789",
                    StudentCode = "203119",
                    Status = "Active",
                    RoomId = null
                }
            );
        }
    }
}