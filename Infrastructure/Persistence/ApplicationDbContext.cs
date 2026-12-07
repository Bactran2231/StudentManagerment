using Microsoft.EntityFrameworkCore;
using StudentManagement.Domain.Entities;

namespace StudentManagement.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Instructor> Instructors => Set<Instructor>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    // Academic structure & scheduling
    public DbSet<Faculty> Faculties => Set<Faculty>();
    public DbSet<TrainingForm> TrainingForms => Set<TrainingForm>();
    public DbSet<FacultyTrainingForm> FacultyTrainingForms => Set<FacultyTrainingForm>();
    public DbSet<Semester> Semesters => Set<Semester>();
    public DbSet<SubjectClass> SubjectClasses => Set<SubjectClass>();

    // Classroom & weighted grading
    public DbSet<ClassPost> ClassPosts => Set<ClassPost>();
    public DbSet<ClassComment> ClassComments => Set<ClassComment>();
    public DbSet<AbsentCalendar> AbsentCalendars => Set<AbsentCalendar>();
    public DbSet<ClassDocument> ClassDocuments => Set<ClassDocument>();
    public DbSet<ScoreComponent> ScoreComponents => Set<ScoreComponent>();
    public DbSet<StudentComponentScore> StudentComponentScores => Set<StudentComponentScore>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();

    // Communication & OTP
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationRead> NotificationReads => Set<NotificationRead>();
    public DbSet<PasswordResetOtp> PasswordResetOtps => Set<PasswordResetOtp>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Student>().HasIndex(s => s.StudentCode).IsUnique();
        modelBuilder.Entity<Student>().HasIndex(s => s.Email).IsUnique();
        modelBuilder.Entity<Student>().Property(s => s.EnrolledOn).HasColumnType("date");
        modelBuilder.Entity<Student>()
            .HasOne(s => s.Faculty)
            .WithMany(f => f.Students)
            .HasForeignKey(s => s.FacultyId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Student>()
            .HasOne(s => s.TrainingForm)
            .WithMany(t => t.Students)
            .HasForeignKey(s => s.TrainingFormId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Instructor>().HasIndex(i => i.Email).IsUnique();

        modelBuilder.Entity<Course>().HasIndex(c => c.CourseCode).IsUnique();
        modelBuilder.Entity<Course>()
            .HasOne(c => c.Instructor)
            .WithMany(i => i.Courses)
            .HasForeignKey(c => c.InstructorId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Role>().HasIndex(r => r.Name).IsUnique();
        modelBuilder.Entity<Role>().Property(r => r.Permissions).HasMaxLength(500).HasDefaultValue(string.Empty);

        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<User>()
            .HasOne(u => u.Role)
            .WithMany(r => r.Users)
            .HasForeignKey(u => u.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Enrollment>()
            .HasIndex(e => new { e.StudentId, e.CourseId })
            .IsUnique();
        modelBuilder.Entity<Enrollment>().Property(e => e.Score).HasPrecision(4, 2);
        modelBuilder.Entity<Enrollment>().Property(e => e.Status).HasMaxLength(30).HasDefaultValue("Active");
        modelBuilder.Entity<Enrollment>()
            .HasOne(e => e.Student)
            .WithMany()
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Enrollment>()
            .HasOne(e => e.Course)
            .WithMany()
            .HasForeignKey(e => e.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Enrollment>()
            .HasOne(e => e.SubjectClass)
            .WithMany(sc => sc.Enrollments)
            .HasForeignKey(e => e.SubjectClassId)
            .OnDelete(DeleteBehavior.SetNull);

        // Faculties & TrainingForms
        modelBuilder.Entity<Faculty>().HasIndex(f => f.Code).IsUnique();
        modelBuilder.Entity<Faculty>().Property(f => f.FoundedDate).HasColumnType("date");
        modelBuilder.Entity<TrainingForm>().HasIndex(t => t.Code).IsUnique();
        modelBuilder.Entity<FacultyTrainingForm>().HasKey(ft => new { ft.FacultyId, ft.TrainingFormId });
        modelBuilder.Entity<FacultyTrainingForm>()
            .HasOne(ft => ft.Faculty)
            .WithMany(f => f.FacultyTrainingForms)
            .HasForeignKey(ft => ft.FacultyId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<FacultyTrainingForm>()
            .HasOne(ft => ft.TrainingForm)
            .WithMany(t => t.FacultyTrainingForms)
            .HasForeignKey(ft => ft.TrainingFormId)
            .OnDelete(DeleteBehavior.Cascade);

        // Semesters & SubjectClasses
        modelBuilder.Entity<Semester>().Property(s => s.StartDate).HasColumnType("date");
        modelBuilder.Entity<Semester>().Property(s => s.EndDate).HasColumnType("date");
        modelBuilder.Entity<SubjectClass>().HasIndex(sc => sc.ClassCode).IsUnique();
        modelBuilder.Entity<SubjectClass>().Property(sc => sc.StartDate).HasColumnType("date");
        modelBuilder.Entity<SubjectClass>().Property(sc => sc.EndDate).HasColumnType("date");
        modelBuilder.Entity<SubjectClass>()
            .HasOne(sc => sc.Course)
            .WithMany()
            .HasForeignKey(sc => sc.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<SubjectClass>()
            .HasOne(sc => sc.Semester)
            .WithMany(s => s.SubjectClasses)
            .HasForeignKey(sc => sc.SemesterId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<SubjectClass>()
            .HasOne(sc => sc.Instructor)
            .WithMany()
            .HasForeignKey(sc => sc.InstructorId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<SubjectClass>()
            .HasOne(sc => sc.TrainingForm)
            .WithMany()
            .HasForeignKey(sc => sc.TrainingFormId)
            .OnDelete(DeleteBehavior.SetNull);

        // Classroom
        modelBuilder.Entity<ClassPost>()
            .HasOne(p => p.SubjectClass)
            .WithMany(sc => sc.Posts)
            .HasForeignKey(p => p.SubjectClassId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ClassPost>()
            .HasOne(p => p.Author)
            .WithMany()
            .HasForeignKey(p => p.AuthorUserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ClassComment>()
            .HasOne(c => c.ClassPost)
            .WithMany(p => p.Comments)
            .HasForeignKey(c => c.ClassPostId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ClassComment>()
            .HasOne(c => c.Author)
            .WithMany()
            .HasForeignKey(c => c.AuthorUserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AbsentCalendar>().Property(a => a.Date).HasColumnType("date");
        modelBuilder.Entity<AbsentCalendar>()
            .HasOne(a => a.SubjectClass)
            .WithMany(sc => sc.AbsentCalendars)
            .HasForeignKey(a => a.SubjectClassId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AbsentCalendar>()
            .HasOne(a => a.CreatedBy)
            .WithMany()
            .HasForeignKey(a => a.CreatedByUserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ClassDocument>()
            .HasOne(d => d.SubjectClass)
            .WithMany(sc => sc.Documents)
            .HasForeignKey(d => d.SubjectClassId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ClassDocument>()
            .HasOne(d => d.UploadedBy)
            .WithMany()
            .HasForeignKey(d => d.UploadedByUserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ScoreComponent>()
            .HasOne(sc => sc.SubjectClass)
            .WithMany(c => c.ScoreComponents)
            .HasForeignKey(sc => sc.SubjectClassId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<StudentComponentScore>()
            .HasIndex(s => new { s.EnrollmentId, s.ScoreComponentId })
            .IsUnique();
        modelBuilder.Entity<StudentComponentScore>().Property(s => s.Score).HasPrecision(4, 2);
        modelBuilder.Entity<StudentComponentScore>()
            .HasOne(s => s.Enrollment)
            .WithMany(e => e.ComponentScores)
            .HasForeignKey(s => s.EnrollmentId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<StudentComponentScore>()
            .HasOne(s => s.ScoreComponent)
            .WithMany(c => c.StudentScores)
            .HasForeignKey(s => s.ScoreComponentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Notifications & OTP
        modelBuilder.Entity<AttendanceRecord>().Property(a => a.Date).HasColumnType("date");
        modelBuilder.Entity<AttendanceRecord>()
            .HasIndex(a => new { a.SubjectClassId, a.StudentId, a.Date, a.Period })
            .IsUnique();
        modelBuilder.Entity<AttendanceRecord>()
            .HasOne(a => a.SubjectClass)
            .WithMany()
            .HasForeignKey(a => a.SubjectClassId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AttendanceRecord>()
            .HasOne(a => a.Student)
            .WithMany()
            .HasForeignKey(a => a.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AttendanceRecord>()
            .HasOne(a => a.MarkedBy)
            .WithMany()
            .HasForeignKey(a => a.MarkedByUserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Notification>()
            .HasOne(n => n.TargetUser)
            .WithMany()
            .HasForeignKey(n => n.TargetUserId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Notification>()
            .HasOne(n => n.SubjectClass)
            .WithMany()
            .HasForeignKey(n => n.SubjectClassId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Notification>()
            .HasOne(n => n.CreatedBy)
            .WithMany()
            .HasForeignKey(n => n.CreatedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<NotificationRead>()
            .HasIndex(nr => new { nr.NotificationId, nr.UserId })
            .IsUnique();
        modelBuilder.Entity<NotificationRead>()
            .HasOne(nr => nr.Notification)
            .WithMany(n => n.Reads)
            .HasForeignKey(nr => nr.NotificationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<NotificationRead>()
            .HasOne(nr => nr.User)
            .WithMany()
            .HasForeignKey(nr => nr.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PasswordResetOtp>().HasIndex(o => o.Email);

        base.OnModelCreating(modelBuilder);
    }
}
