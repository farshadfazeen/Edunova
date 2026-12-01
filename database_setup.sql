
USE Student_Management_System;
GO

IF OBJECT_ID('dbo.Students', 'U') IS NULL
BEGIN
    CREATE TABLE Students (
        Student_ID NVARCHAR(50) PRIMARY KEY,
        Student_Name NVARCHAR(150) NOT NULL,
        Date_of_Birth DATE NOT NULL,
        Email NVARCHAR(150),
        Phone_Number NVARCHAR(30)
    );
END;
GO

IF OBJECT_ID('dbo.Courses', 'U') IS NULL
BEGIN
    CREATE TABLE Courses (
        Course_ID NVARCHAR(50) PRIMARY KEY,
        Course_Name NVARCHAR(150) NOT NULL,
        Duration_Weeks INT NOT NULL,
        Fee DECIMAL(12,2) NOT NULL
    );
END;
GO

IF OBJECT_ID('dbo.Enrollments', 'U') IS NULL
BEGIN
    CREATE TABLE Enrollments (
        Enrollment_ID NVARCHAR(50) PRIMARY KEY,
        Student_ID NVARCHAR(50) NOT NULL,
        Course_ID NVARCHAR(50) NOT NULL,
        Enrollment_Date DATE NOT NULL,

        FOREIGN KEY (Student_ID)
            REFERENCES Students(Student_ID),

        FOREIGN KEY (Course_ID)
            REFERENCES Courses(Course_ID)
    );
END;
GO

IF OBJECT_ID('dbo.Grades', 'U') IS NULL
BEGIN
    CREATE TABLE Grades (
        Enrollment_ID NVARCHAR(50) NOT NULL,
        Course_ID NVARCHAR(50) NOT NULL,
        Grade NVARCHAR(50) NOT NULL,

        PRIMARY KEY (Enrollment_ID, Course_ID),

        FOREIGN KEY (Enrollment_ID)
            REFERENCES Enrollments(Enrollment_ID),

        FOREIGN KEY (Course_ID)
            REFERENCES Courses(Course_ID)
    );
END;
GO

PRINT 'Database setup completed successfully.';
GO
