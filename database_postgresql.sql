CREATE TABLE IF NOT EXISTS public."Students" (
    "Student_ID" VARCHAR(50) PRIMARY KEY,
    "Student_Name" VARCHAR(150) NOT NULL,
    "Date_of_Birth" DATE NOT NULL,
    "Email" VARCHAR(150),
    "Phone_Number" VARCHAR(30)
);

CREATE TABLE IF NOT EXISTS public."Courses" (
    "Course_ID" VARCHAR(50) PRIMARY KEY,
    "Course_Name" VARCHAR(150) NOT NULL,
    "Duration_Weeks" INTEGER NOT NULL,
    "Fee" NUMERIC(12,2) NOT NULL
);

CREATE TABLE IF NOT EXISTS public."Enrollments" (
    "Enrollment_ID" VARCHAR(50) PRIMARY KEY,
    "Student_ID" VARCHAR(50) NOT NULL
        REFERENCES public."Students"("Student_ID"),
    "Course_ID" VARCHAR(50) NOT NULL
        REFERENCES public."Courses"("Course_ID"),
    "Enrollment_Date" DATE NOT NULL
);

CREATE TABLE IF NOT EXISTS public."Grades" (
    "Enrollment_ID" VARCHAR(50) NOT NULL
        REFERENCES public."Enrollments"("Enrollment_ID"),
    "Course_ID" VARCHAR(50) NOT NULL
        REFERENCES public."Courses"("Course_ID"),
    "Grade" VARCHAR(50) NOT NULL,
    PRIMARY KEY ("Enrollment_ID", "Course_ID")
);

ALTER TABLE public."Students" ENABLE ROW LEVEL SECURITY;
ALTER TABLE public."Courses" ENABLE ROW LEVEL SECURITY;
ALTER TABLE public."Enrollments" ENABLE ROW LEVEL SECURITY;
ALTER TABLE public."Grades" ENABLE ROW LEVEL SECURITY;

REVOKE ALL ON TABLE
    public."Students",
    public."Courses",
    public."Enrollments",
    public."Grades"
FROM anon, authenticated;