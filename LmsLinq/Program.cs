using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;
using Microsoft.VisualBasic;
using static System.Collections.Specialized.BitVector32;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);


// gpa > 2


// selectMany => allow projection
// source => studentProfile
// target => ernrollments

var names = db.DepartmentList
    .Where(d => d.Code == "CS")
    .SelectMany(d => d.Courses)
    .SelectMany(c => c.Sections)
    .Where(s => s.Term.TermCode == "2026-SPRING")
    .SelectMany(s => s.Instructors)
    .Select(t => t.Instructor.User.FirstName)
    .Distinct();
//  q1
var today = new DateTime(2026, 3, 15);
var student = db.StudentList
      .Where(student => student is not null && student.AdmissionDate.Year == 2025 && (!student.User.LastLoginAtUtc.HasValue || student.User.LastLoginAtUtc.Value <= today.AddDays(-30)))
      .OrderBy(student => student.User.LastLoginAtUtc.HasValue ? 1 : 0)
      .ThenBy(student => student.User.LastLoginAtUtc)
      .Select(student =>new  { 
       student.StudentNumber,
       studentName = student.User.FirstName + " " + student.User.LastName,
       lastlogin =student.User.LastLoginAtUtc.HasValue ? student.User.LastLoginAtUtc.Value.ToString("yyyy-MM-dd") : "Never"
      } 
      );
//in query syntax
var studentQuery = from Student in db.StudentList
                   where Student is not null && Student.AdmissionDate.Year == 2025 && (!Student.User.LastLoginAtUtc.HasValue || Student.User.LastLoginAtUtc.Value <= today.AddDays(-30))
                   orderby Student.User.LastLoginAtUtc.HasValue ? 1 : 0, Student.User.LastLoginAtUtc
                   select new
                   {
                       Student.StudentNumber,
                       studentName = Student.User.FirstName + " " + Student.User.LastName,
                       lastlogin = Student.User.LastLoginAtUtc.HasValue ? Student.User.LastLoginAtUtc.Value.ToString("yyyy-MM-dd") : "Never"
                   };
foreach (var s in student)
{
    Console.WriteLine($"{s.StudentNumber} {s.studentName} {s.lastlogin}");
}
// q2
var module = db.CourseList
    .Where(course => course.Code == "CS101")
    .SelectMany(Course => Course.Modules)
    .OrderBy(module => module.SortOrder)
    .FirstOrDefault();

var lessons = module?.Lessons
    .OrderBy(lesson => lesson.SortOrder)
    .ToList() ?? [];

var totalMinutes = lessons.Sum(lesson => lesson.EstimatedMinutes);
int number = 1;

foreach (var lesson in lessons)
{
    var min = lesson.EstimatedMinutes ?? 0;
    Console.WriteLine($"{number++}. {lesson.Title} ({min} min)");
}
Console.WriteLine($"Total: {totalMinutes} min");
//Query syntax
var lessonsQuery =  (
    from Course in db.CourseList
    where Course.Code == "CS101"
    from Module in Course.Modules
    orderby Module.SortOrder
    select Module
).FirstOrDefault();

var lessonsQuery2 = from Lesson in lessonsQuery?.Lessons ?? new List<Lesson>()
                    orderby Lesson.SortOrder
                    select Lesson;
var totalMinutesQuery = lessonsQuery2.Sum(lesson => lesson.EstimatedMinutes);
var numberQuery = 1;
foreach (var lesson in lessonsQuery2)
{
    var min = lesson.EstimatedMinutes ?? 0;
    Console.WriteLine($"{numberQuery++}. {lesson.Title} ({min} min)");
}
Console.WriteLine($"Total: {totalMinutesQuery} min");

//q3

var emptySections = db.SectionList
    .Where(section => section is not null
        && section.Term is not null
        && section.Term.TermCode == "2026-SPRING"
        && (section.Enrollments is null || !section.Enrollments.Any()))
    .OrderBy(section => section.SectionCode)
    .ToList();

foreach (var section in emptySections)
{
    var courseTitle = section.Course?.Title ?? string.Empty;
    Console.WriteLine($"{section.SectionCode}  {courseTitle}  (capacity {section.Capacity})");
}

//Query syntax
var emptySectionsQuery = (
    from section in db.SectionList
    where section is not null
        && section.Term is not null
        && section.Term.TermCode == "2026-SPRING"
        && (section.Enrollments is null || !section.Enrollments.Any())
    orderby section.SectionCode
    select section
).ToList();

foreach (var section in emptySectionsQuery)
{
    var courseTitle = section.Course?.Title ?? string.Empty;
    Console.WriteLine($"{section.SectionCode}  {courseTitle}  (capacity {section.Capacity})");
}
//q4
var instructors = db.InstructorList
            .OrderBy(instruct => instruct.HireDate)
            .Select(instructor => new
            {
              hireDate=instructor.HireDate.ToString("yyyy-MM-dd"),
                name = instructor.User.FirstName + " " + instructor.User.LastName,
                title= instructor.AcademicTitle

            })
            .Take(5);
foreach (var instructor in instructors)
    Console.WriteLine($"{instructor.hireDate} {instructor.name} {instructor.title}");

//Query syntax
var instructorsQuery = (
    from instructor in db.InstructorList
    orderby instructor.HireDate
    select new
    {
        hireDate = instructor.HireDate.ToString("yyyy-MM-dd"),
        name = instructor.User.FirstName + " " + instructor.User.LastName,
        title = instructor.AcademicTitle
    }
).Take(5);
foreach (var instructor in instructorsQuery)
    Console.WriteLine($"{instructor.hireDate} {instructor.name} {instructor.title}");

//q5

int GetDayOrder(char dayCode) => dayCode switch
{
    'S' => 0,
    'M' => 1,
    'T' => 2,
    'W' => 3,
    'R' => 4,
   'F' => 5,
    _ => 6
};

var studentSchedule = db.EnrollmentList
    .Where(enrollment => enrollment is not null
        && enrollment.Student is not null
        && enrollment.Student.StudentNumber == "S202500108"
        && enrollment.EnrollmentStatus.IsActive
        && enrollment.Section?.Term?.TermCode == "2026-SPRING")
    .SelectMany(enrollment => (enrollment.Section?.MeetingSlots ?? [])
        .Select(slot => new
        {
            slot.DayCode,
            slot.StartTime,
            slot.EndTime,
            CourseCode = enrollment.Section?.Course?.Code ?? string.Empty,
            CourseTitle = enrollment.Section?.Course?.Title ?? string.Empty,
            RoomName = slot.Section.Location ?? enrollment.Section?.Location ?? string.Empty
        }))
    .OrderBy(slotItem => GetDayOrder(slotItem.DayCode))
    .ThenBy(slotItem => slotItem.StartTime);


foreach (var slotItem in studentSchedule)
{
    var start = slotItem.StartTime.ToString(@"hh\:mm");
    var end = slotItem.EndTime.ToString(@"hh\:mm");
    Console.WriteLine($"{slotItem.DayCode} {start}-{end}  {slotItem.CourseCode} {slotItem.CourseTitle}  @ {slotItem.RoomName}");
}
//  Query syntax
var studentScheduleQuery = (
    from enrollment in db.EnrollmentList
    where enrollment is not null
        && enrollment.Student is not null
        && enrollment.Student.StudentNumber == "S202500108"
        && enrollment.EnrollmentStatus.IsActive
        && enrollment.Section?.Term?.TermCode == "2026-SPRING"
    from slot in (enrollment.Section?.MeetingSlots ?? new List<SectionMeetingSlot>())
    orderby GetDayOrder(slot.DayCode), slot.StartTime
    select new
    {
        slot.DayCode,
        slot.StartTime,
        slot.EndTime,
        CourseCode = enrollment.Section?.Course?.Code ?? string.Empty,
        CourseTitle = enrollment.Section?.Course?.Title ?? string.Empty,
        RoomName = slot.Section.Location ?? enrollment.Section?.Location ?? string.Empty
    }
);
foreach (var scheduleItem in studentScheduleQuery)
{
    var startTimeText = scheduleItem.StartTime.ToString(@"hh\:mm");
    var endTimeText = scheduleItem.EndTime.ToString(@"hh\:mm");
    var roomText = string.IsNullOrWhiteSpace(scheduleItem.RoomName) ? "TBA" : scheduleItem.RoomName;

    Console.WriteLine($"{scheduleItem.DayCode} {startTimeText}-{endTimeText}  {scheduleItem.CourseCode} {scheduleItem.CourseTitle}  @ {roomText}");
}

//q6

var instructorDashboard = db.SectionList
                          .Where(section => section.Term.TermCode == "2026-SPRING"
                           && section.Instructors.Any(sectionInstructor =>
                           sectionInstructor.Instructor.EmployeeNumber == "EMP-2015-1000"))
                           .Select(section =>
                           {
                               var enrollments = section.Enrollments ?? [];
                               var enrolledCount = enrollments.Count(enrollment =>
                                    enrollment.EnrollmentStatus.IsActive);

                               var waitlistCount = enrollments.Count(enrollment =>
                                 enrollment.EnrollmentStatus.Code == "WAITLIST");

                               int capacity = section.Capacity;
                               var fillPercent = capacity > 0
                                   ? (int)Math.Round(enrolledCount * 100.0 / capacity)
                                   : 0;

                               return new
                               {
                                   section.SectionCode,
                                   EnrolledCount = enrolledCount,
                                   Capacity = capacity,
                                   FillPercent = fillPercent,
                                   WaitlistCount = waitlistCount
                               };
                           })
    .OrderByDescending(dashboardItem => dashboardItem.FillPercent)
    .ThenByDescending(dashboardItem => dashboardItem.EnrolledCount)
    .ThenBy(dashboardItem => dashboardItem.SectionCode);
foreach (var dashboardItem in instructorDashboard)
{
    Console.WriteLine($"{dashboardItem.SectionCode}  {dashboardItem.EnrolledCount}/{dashboardItem.Capacity} ({dashboardItem.FillPercent}%)  waitlist {dashboardItem.WaitlistCount}");
}
//QuerySyntax
var instructorDashboardQuery = (
    from section in db.SectionList
    where section is not null
        && section.Term?.TermCode == "2026-SPRING"
        && section.Instructors.Any(sectionInstructor =>
            sectionInstructor?.Instructor?.EmployeeNumber == "EMP-2015-1000")
    let enrollments = section.Enrollments ?? []
    let enrolledCount = enrollments.Count(enrollment =>
        enrollment.EnrollmentStatus.IsActive)
    let waitlistCount = enrollments.Count(enrollment =>
         enrollment.EnrollmentStatus.Code == "WAITLIST")
    let capacity = (int)section.Capacity
    let fillPercent = capacity > 0
        ? (int)Math.Round(enrolledCount * 100.0 / capacity)
        : 0
    orderby fillPercent descending, enrolledCount descending, section.SectionCode ascending
    select new
    {
        section.SectionCode,
        EnrolledCount = enrolledCount,
        Capacity = capacity,
        FillPercent = fillPercent,
        WaitlistCount = waitlistCount
    }
).ToList();

foreach (var dashboardItem in instructorDashboardQuery)
{
    Console.WriteLine($"{dashboardItem.SectionCode}  {dashboardItem.EnrolledCount}/{dashboardItem.Capacity} ({dashboardItem.FillPercent}%)  waitlist {dashboardItem.WaitlistCount}");
}

//q7
var paymentSummary = db.PaymentMethodList
    .Where(paymentMethod => paymentMethod is not null)
    .Select(paymentMethod =>
    {
        var payments = (paymentMethod.Payments ?? [])
             .Where(payment => payment is not null)
             .ToList();
        var totalCollected = payments.Sum(payment => payment.Amount);
        var largestPayment = payments.Any()
            ? payments.Max(payment => payment.Amount)
            : 0m;
        return new
        {
            MethodName = paymentMethod.Name ?? string.Empty,
            TotalCollected = totalCollected,
            LargestPayment = largestPayment


        };
    }
    )
    .OrderByDescending(methodSummary => methodSummary.TotalCollected);
foreach (var methodSummary in paymentSummary)
{
    Console.WriteLine($"{methodSummary.MethodName,-38} {methodSummary.TotalCollected:N0} EGP   largest {methodSummary.LargestPayment:N0}");
}
//QuerySyntax
var paymentSummaryQuery = (
    from paymentMethod in db.PaymentMethodList
    where paymentMethod is not null
    join payment in db.PaymentList.Where(paymentItem => paymentItem is not null)
        on paymentMethod.Id equals payment.PaymentMethodId into methodPayments
    let payments = methodPayments.ToList()
    let totalCollected = payments.Sum(paymentItem => paymentItem.Amount)
    let largestPayment = payments.Count > 0
        ? payments.Max(paymentItem => paymentItem.Amount)
        : 0m
    orderby totalCollected descending
    select new
    {
        MethodName = paymentMethod.Name ?? string.Empty,
        TotalCollected = totalCollected,
        LargestPayment = largestPayment
    }
);

foreach (var methodSummary in paymentSummaryQuery)
{
    Console.WriteLine($"{methodSummary.MethodName,-38} {methodSummary.TotalCollected:N0} EGP   largest {methodSummary.LargestPayment:N0}");
}
// q8
const string targetTermCode = "2026-SPRING";

var freeInstructors = db.InstructorList
    .Where(instructor => instructor is not null
        && !(instructor.SectionAssignments ?? []).Any(assignment =>
            assignment.Section.Term.TermCode == targetTermCode))
    .Select(instructor => new
    {
        DepartmentCode = instructor.Department?.Code ?? string.Empty,
        FullName = instructor.User?.FirstName + " "+ instructor.User?.LastName ?? string.Empty,
        AcademicTitle = instructor.AcademicTitle ?? string.Empty
    })
    .OrderBy(instructorSummary => instructorSummary.DepartmentCode)
    .ThenBy(instructorSummary => instructorSummary.FullName)
    .ToList();

foreach (var instructorSummary in freeInstructors)
{
    Console.WriteLine($"{instructorSummary.DepartmentCode}  {instructorSummary.FullName} ({instructorSummary.AcademicTitle})");
}
//QuerySynax
var freeInstructorsQuery = (
    from instructor in db.InstructorList
    where instructor is not null
        && !(
            from assignment in (instructor.SectionAssignments ?? [])
            where assignment?.Section?.Term?.TermCode == targetTermCode
            select assignment
        ).Any()
    let departmentCode = instructor.Department?.Code ?? string.Empty
    let fullName = instructor.User?.FirstName + " " + instructor.User?.LastName ?? string.Empty
    let academicTitle = instructor.AcademicTitle ?? string.Empty
    orderby departmentCode ascending, fullName ascending
    select new
    {
        DepartmentCode = departmentCode,
        FullName = fullName,
        AcademicTitle = academicTitle
    }
);

foreach (var instructorSummary in freeInstructorsQuery)
{
    Console.WriteLine($"{instructorSummary.DepartmentCode}  {instructorSummary.FullName} ({instructorSummary.AcademicTitle})");
}
//q9

var searchTerm = "data"; 

var courseResults = db.CourseList
    .Where(course => course is not null
        && (
            (course.Code ?? string.Empty).Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
            || (course.Title ?? string.Empty).Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
        ))
    .Select(course => new
    {
        Kind = "Course",
        Code = course.Code ?? string.Empty,
        Title = course.Title ?? string.Empty
    });

var programResults = db.ProgramList
    .Where(program => program is not null
        && (
            (program.Code ?? string.Empty).Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
            || (program.Name ?? string.Empty).Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
        ))
    .Select(program => new
    {
        Kind = "Program",
        Code = program.Code ?? string.Empty,
        Title = program.Name ?? string.Empty
    });

var departmentResults = db.DepartmentList
    .Where(department => department is not null
        && (
            (department.Code ?? string.Empty).Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
            || (department.Name ?? string.Empty).Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
        ))
    .Select(department => new
    {
        Kind = "Department",
        Code = department.Code ?? string.Empty,
        Title = department.Name ?? string.Empty
    });

var mixedSearchResults = courseResults
    .Concat(programResults)
    .Concat(departmentResults)
    .ToList();

var coursesTab = mixedSearchResults
    .Where(searchItem => searchItem.Kind == "Course")
    .OrderBy(searchItem => searchItem.Code)
    .ToList();

Console.WriteLine($"{mixedSearchResults.Count} results; Courses tab:");
foreach (var courseItem in coursesTab)
{
    Console.WriteLine($"{courseItem.Code} {courseItem.Title}");
}
//q10
var promotionQueue = db.SectionList
            .Where(section => section.Term?.TermCode == "2026-SPRING")
            .Select(section =>
            {
                var enrollments = section.Enrollments ?? [];
                var activeEnrolledCount = enrollments.Count(enrollment => enrollment is not null
                                                 && enrollment.EnrollmentStatus.IsActive);

                var nextWaitlisted = enrollments
                                    .Where(enrollment =>
                                        enrollment is not null
                                        && enrollment.EnrollmentStatus?.Code == "WAITLIST")
                                    .OrderBy(enrollment => enrollment.WaitlistPosition)
                                    .FirstOrDefault();
                return new
                {
                    SectionCode = section.SectionCode ?? string.Empty,
                    HasFreeSeats = activeEnrolledCount < section.Capacity,
                    StudentNumber = nextWaitlisted?.Student?.StudentNumber
                };
            })
    .Where(promotionItem => promotionItem.HasFreeSeats
        && !string.IsNullOrWhiteSpace(promotionItem.StudentNumber))
    .OrderBy(promotionItem => promotionItem.SectionCode);

foreach (var promotionItem in promotionQueue)
{
    Console.WriteLine($"{promotionItem.SectionCode}: promote {promotionItem.StudentNumber} (waitlist #1)");
}
//QuerySyntax
var promotionQueueQuery = (
    from section in db.SectionList
    where section is not null
        && section.Term?.TermCode == targetTermCode
    let enrollments = (section.Enrollments ?? [])
        .Where(enrollment => enrollment is not null)
        .ToList()
    let activeEnrolledCount = enrollments.Count(enrollment =>
        enrollment.EnrollmentStatus is not null
        && enrollment.EnrollmentStatus.IsActive
        && enrollment.EnrollmentStatus.Code != "WAITLIST")
    let nextWaitlisted = (
        from enrollment in enrollments
        where enrollment.EnrollmentStatus?.Code == "WAITLIST"
        orderby enrollment.Id ascending
        select enrollment
    ).FirstOrDefault()
    let studentNumber = nextWaitlisted?.Student?.StudentNumber
    where activeEnrolledCount < section.Capacity
        && !string.IsNullOrWhiteSpace(studentNumber)
    orderby section.SectionCode ascending
    select new
    {
        section.SectionCode,
        StudentNumber = studentNumber
    }
);

//foreach (var promotionItem in promotionQueueQuery)
//{
//    Console.WriteLine($"{promotionItem.SectionCode}: promote {promotionItem.StudentNumber} (waitlist #1)");
//}
//q11

const string targetSectionCode = "CS101-T6-S1";
const int pageSize = 10;
const int pageNumber = 2;

var rosterPage = db.EnrollmentList
    .Where(enrollment => enrollment is not null
        && enrollment.Section is not null
        && enrollment.Section.SectionCode == targetSectionCode
        && enrollment.EnrollmentStatus.IsActive
        && enrollment.Student is not null
        && enrollment.Student.User is not null)
    .Select(enrollment => new
    {
        LastName = enrollment.Student.User.LastName ?? string.Empty,
        FirstName = enrollment.Student.User.FirstName ?? string.Empty,
        StudentNumber = enrollment.Student.StudentNumber ?? string.Empty
    })
    .OrderBy(studentEntry => studentEntry.LastName)
    .ThenBy(studentEntry => studentEntry.FirstName)
    .ThenBy(studentEntry => studentEntry.StudentNumber)
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize)
    .ToList();

var rosterLine = string.Join(" | ", rosterPage.Select(studentEntry => $"{studentEntry.LastName}, {studentEntry.FirstName}"));
Console.WriteLine(rosterLine);
//QuerySyntax
var rosterPageQuery = (
    from enrollment in db.EnrollmentList
    where enrollment is not null
        && enrollment.Section?.SectionCode == targetSectionCode
        && enrollment.EnrollmentStatus?.IsActive == true
        && enrollment.Student?.User is not null
    let lastName = enrollment.Student.User.LastName ?? string.Empty
    let firstName = enrollment.Student.User.FirstName ?? string.Empty
    let studentNumber = enrollment.Student.StudentNumber ?? string.Empty
    orderby lastName ascending, firstName ascending, studentNumber ascending
    select new
    {
        LastName = lastName,
        FirstName = firstName,
        StudentNumber = studentNumber
    }
).Skip((pageNumber - 1) * pageSize)
 .Take(pageSize);


var rosterLineQuery = string.Join(
    " | ",
    rosterPageQuery.Select(studentEntry => $"{studentEntry.LastName}, {studentEntry.FirstName}")
);

Console.WriteLine(rosterLineQuery);
//q12

var invoiceSummary = db.InvoiceList
    .Where(invoice => invoice is not null
        && invoice.InvoiceNumber == "INV-2026-SPRING-S202100014")
    .Select(invoice =>
    {
        var lines = (invoice.Items ?? [])
            .Where(line => line is not null)
            .Select(line => new
            {
                Description = line.Description ?? string.Empty,
                Amount = line.LineAmount
            })
            .ToList();

        var totalAmount = lines.Sum(line => line.Amount);
        var paidAmount = (invoice.Payments ?? [])
            .Where(payment => payment is not null)
            .Sum(payment => payment.Amount);

        return new
        {
            Lines = lines,
            TotalAmount = totalAmount,
            PaidAmount = paidAmount,
            RemainingAmount = totalAmount - paidAmount
        };
    })
    .FirstOrDefault();

foreach (var invoiceLine in invoiceSummary.Lines)
{
    Console.WriteLine($"{invoiceLine.Description,-45} {invoiceLine.Amount}");
}

Console.WriteLine($"Total {invoiceSummary.TotalAmount}  Paid {invoiceSummary.PaidAmount}  Remaining {invoiceSummary.RemainingAmount}");
//QuerySyntax
var invoiceSummaryQuery = (
    from invoice in db.InvoiceList
    where invoice is not null
        && invoice.InvoiceNumber == "INV-2026-SPRING-S202100014"
    let lines = (
        from line in (invoice.Items ?? [])
        where line is not null
        select new
        {
            Description = line.Description ?? string.Empty,
            Amount = line.LineAmount
        }
    ).ToList()
    let totalAmount = lines.Sum(line => line.Amount)
    let paidAmount = (
        from payment in (invoice.Payments ?? [])
        where payment is not null
        select payment.Amount
    ).Sum()
    select new
    {
        Lines = lines,
        TotalAmount = totalAmount,
        PaidAmount = paidAmount,
        RemainingAmount = totalAmount - paidAmount
    }
).FirstOrDefault();

foreach (var invoiceLine in invoiceSummaryQuery.Lines)
{
    Console.WriteLine($"{invoiceLine.Description,-45} {invoiceLine.Amount}");
}

Console.WriteLine($"Total {invoiceSummaryQuery.TotalAmount}  Paid {invoiceSummaryQuery.PaidAmount}  Remaining {invoiceSummaryQuery.RemainingAmount}");

//q13



var unpaidStudentEmails = db.InvoiceList
    .Where(invoice => invoice is not null
        && invoice.Student?.User?.Email is not null
        && (invoice.Items ?? [])
            .Where(line => line is not null)
            .Sum(line => line.LineAmount)
        > (invoice.Payments ?? [])
            .Where(payment => payment is not null)
            .Sum(payment => payment.Amount))
    .Select(invoice => invoice.Student.User.Email!)
    .Where(email => !string.IsNullOrWhiteSpace(email))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .OrderBy(email => email)
    .Chunk(100);


foreach (var emailBatch in unpaidStudentEmails)
{
    Console.WriteLine($"batch of {emailBatch.Length}: {emailBatch.First()} .. {emailBatch.Last()}");
}
//iQuerySyntax
var unpaidStudentEmailsQuery = (
    from invoice in db.InvoiceList
    where invoice is not null
        && invoice.Student?.User?.Email is not null
        && (invoice.Items ?? [])
            .Where(line => line is not null)
            .Sum(line => line.LineAmount)
        > (invoice.Payments ?? [])
            .Where(payment => payment is not null)
            .Sum(payment => payment.Amount)
    let email = invoice.Student.User.Email!
    where !string.IsNullOrWhiteSpace(email)
    select email
).Distinct(StringComparer.OrdinalIgnoreCase);
foreach (var emailBatch in unpaidStudentEmailsQuery
    .OrderBy(email => email)
    .Chunk(100))
{
    Console.WriteLine($"batch of {emailBatch.Length}: {emailBatch.First()} .. {emailBatch.Last()}");
}
//q14

const string targetStudentNumber = "S202400059";

var advisorResult = db.StudentList
    .Where(student => student is not null
        && student.StudentNumber == targetStudentNumber)
    .Select(student =>
    {
        var activeMembership = (student.Memberships ?? [])
            .Where(membership => membership is not null
                && membership.IsActive
                && !membership.IsDeleted
                && membership.Program is not null
                && !membership.Program.IsDeleted)
            .OrderByDescending(membership => membership.JoinedAtUtc)
            .FirstOrDefault();

        var program = activeMembership?.Program;
        var programCode = program?.Code ?? string.Empty;


        var passedEnrollments = (student.Enrollments ?? [])
            .Where(enrollment => enrollment is not null
                && enrollment.Section?.Course is not null
                && enrollment.FinalScore.HasValue
                && enrollment.FinalScore.Value >= enrollment.Section.Course.PassingScore)
            .ToList();

        var passedCourseIds = passedEnrollments
            .Select(enrollment => enrollment.Section.Course.Id)
            .Distinct()
            .ToHashSet();


        var programCourses = (program?.ProgramCourses ?? [])
            .Where(programCourse => programCourse is not null
                && programCourse.Course is not null
                && programCourse.Course.IsActive)
            .Select(programCourse => programCourse.Course)
            .DistinctBy(course => course.Id)
            .ToList();


        var eligibleCourses = programCourses
            .Where(course => !passedCourseIds.Contains(course.Id)
                && (course.Prerequisites ?? []).All(prerequisite =>
                    prerequisite is not null
                    && passedEnrollments.Any(enrollment =>
                        enrollment.Section.Course.Id == prerequisite.PrerequisiteCourseId
                        && enrollment.FinalScore!.Value >= prerequisite.MinimumGradePercent)))
            .OrderBy(course => course.Code)
            .Select(course => course.Code)
            .ToList();

        return new
        {
            ProgramCode = programCode,
            PassedCount = passedCourseIds.Count,
            EligibleCourses = eligibleCourses
        };
    })
    .FirstOrDefault();

if (advisorResult is null)
{
    Console.WriteLine($"Student {targetStudentNumber} not found.");
}
else
{
    Console.WriteLine($"{advisorResult.ProgramCode}, passed {advisorResult.PassedCount} courses");
    Console.WriteLine(string.Join(", ", advisorResult.EligibleCourses));
}

//inQuerySyntax
var advisorResultQuery = (
    from studentt in db.StudentList
    where studentt is not null
        && studentt.StudentNumber == targetStudentNumber
    let activeMembership = (
        from membership in (studentt.Memberships ?? [])
        where membership is not null
            && membership.IsActive
            && !membership.IsDeleted
            && membership.Program is not null
            && !membership.Program.IsDeleted
        orderby membership.JoinedAtUtc descending
        select membership
    ).FirstOrDefault()
    let program = activeMembership?.Program
    let programCode = program?.Code ?? string.Empty
    let passedEnrollments = (
        from enrollment in (studentt.Enrollments ?? [])
        where enrollment is not null
            && enrollment.Section?.Course is not null
            && enrollment.FinalScore.HasValue
            && enrollment.FinalScore.Value >= enrollment.Section.Course.PassingScore
        select enrollment
    ).ToList()
    let passedCourseIds = passedEnrollments
        .Select(enrollment => enrollment.Section.Course.Id)
        .Distinct()
        .ToHashSet()
    let programCourses = (
        from programCourse in (program?.ProgramCourses ?? [])
        where programCourse is not null
            && programCourse.Course is not null
            && programCourse.Course.IsActive
        select programCourse.Course
    ).DistinctBy(course => course.Id)
     .ToList()
    let eligibleCourses = (
        from course in programCourses
        where !passedCourseIds.Contains(course.Id)
            && (course.Prerequisites ?? []).All(prerequisite =>
                prerequisite is not null
                && passedEnrollments.Any(enrollment =>
                    enrollment.Section.Course.Id == prerequisite.PrerequisiteCourseId
                    && enrollment.FinalScore!.Value >= prerequisite.MinimumGradePercent))
        orderby course.Code ascending
        select course.Code
    ).ToList()
    select new
    {
        ProgramCode = programCode,
        PassedCount = passedCourseIds.Count,
        EligibleCourses = eligibleCourses
    }
).FirstOrDefault();

//q15
var probationAbsences = db.StudentList
    .Where(student => student is not null
        && student.CurrentGpa.HasValue
        && student.CurrentGpa.Value < 2.0m)
    .SelectMany(student => (student.Enrollments ?? [])
        .Where(enrollment => enrollment is not null
            && enrollment.Section?.Term?.TermCode == "2026-SPRING"
            && enrollment.Section?.Course is not null
            && (enrollment.AttendanceRecords ?? []).Any(attendanceRecord =>
                attendanceRecord is not null
                && attendanceRecord.AttendanceStatus.Code == "ABSENT")) 
        .Select(enrollment => new
        {
            StudentNumber = student.StudentNumber,
            Gpa = student.CurrentGpa!.Value,
            CourseCode = enrollment.Section.Course.Code
        }))
    .OrderBy(item => item.Gpa)
    .ThenBy(item => item.StudentNumber)
    .ThenBy(item => item.CourseCode)
    .ToList();

foreach (var item in probationAbsences)
{
    Console.WriteLine($"{item.StudentNumber} {item.Gpa:0.00}  {item.CourseCode}");
}
//inQuerySyntax
var probationAbsencesQuery = (
    from student3 in db.StudentList
    where student3 is not null
        && student3.CurrentGpa.HasValue
        && student3.CurrentGpa.Value < 2.0m
    from enrollment in (student3.Enrollments ?? [])
    where enrollment is not null
        && enrollment.Section?.Term?.TermCode == "2026-SPRING"
        && enrollment.Section?.Course is not null
        && (enrollment.AttendanceRecords ?? []).Any(attendanceRecord =>
            attendanceRecord is not null
            && attendanceRecord.AttendanceStatus.Code == "ABSENT")
    orderby student3.CurrentGpa.Value, student3.StudentNumber, enrollment.Section.Course.Code
    select new
    {
        StudentNumber = student3.StudentNumber,
        Gpa = student3.CurrentGpa!.Value,
        CourseCode = enrollment.Section.Course.Code
    }
).ToList();
//q16

var perfectAttendanceAwards = db.EnrollmentList
    .Where(enrollment => enrollment is not null
        && enrollment.Section is not null
        && enrollment.Section.Term is not null
        && enrollment.Section.Term.TermCode == "2025-SPRING"
        && enrollment.Section.Course is not null
        && enrollment.Student is not null)
    .Select(enrollment =>
    {
        var sectionSessions = (enrollment.Section.AttendanceSessions ?? [])
            .Where(attendanceSession => attendanceSession is not null)
            .ToList();

        var attendanceRecords = (enrollment.AttendanceRecords ?? [])
            .Where(attendanceRecord => attendanceRecord is not null)
            .ToList();

        var totalSessionsCount = sectionSessions.Count;

        var attendedOnTimeCount = attendanceRecords.Count(attendanceRecord =>
            attendanceRecord.AttendanceStatus.Code == "PRESENT"
            || (attendanceRecord.AttendanceStatus.Code == "ATTENDED" && attendanceRecord.MinutesLate<=0));

        var hasAnyAbsenceOrLate = attendanceRecords.Any(attendanceRecord =>
            attendanceRecord.AttendanceStatus is null
            || attendanceRecord.AttendanceStatus.Code != "PRESENT"
            || attendanceRecord.MinutesLate > 0);

        var isPerfectAttendance = totalSessionsCount > 0
            && !hasAnyAbsenceOrLate
            && attendedOnTimeCount >= totalSessionsCount;

        return new
        {
            StudentNumber = enrollment.Student.StudentNumber,
            CourseCode = enrollment.Section.Course.Code,
            SessionsCount = totalSessionsCount,
            IsPerfectAttendance = isPerfectAttendance
        };
    })
    .Where(awardCandidate => awardCandidate.IsPerfectAttendance)
    .OrderBy(awardCandidate => awardCandidate.StudentNumber)
    .ThenBy(awardCandidate => awardCandidate.CourseCode)
    .ToList();

foreach (var awardItem in perfectAttendanceAwards)
{
    Console.WriteLine($"{awardItem.StudentNumber}  {awardItem.CourseCode}  ({awardItem.SessionsCount} sessions)");
}
//inQuerySyntax
var perfectAttendanceAwardsQuery = (
    from enrollment in db.EnrollmentList
    where enrollment is not null
        && enrollment.Section is not null
        && enrollment.Section.Term is not null
        && enrollment.Section.Term.TermCode == targetTermCode
        && enrollment.Section.Course is not null
        && enrollment.Student is not null
    let sectionSessionsCount = (
        from attendanceSession in (enrollment.Section.AttendanceSessions ?? [])
        where attendanceSession is not null
        select attendanceSession
    ).Count()
    let attendanceRecords = (
        from attendanceRecord in (enrollment.AttendanceRecords ?? [])
        where attendanceRecord is not null
        select attendanceRecord
    ).ToList()
    let attendedOnTimeCount = attendanceRecords.Count(attendanceRecord =>
        attendanceRecord.AttendanceStatus is not null
        && (attendanceRecord.AttendanceStatus.Code == "PRESENT"
            || (attendanceRecord.AttendanceStatus.Code == "ATTENDED" && attendanceRecord.MinutesLate <= 0)))
    let hasAnyAbsenceOrLate = attendanceRecords.Any(attendanceRecord =>
        attendanceRecord.AttendanceStatus is null
        || (attendanceRecord.AttendanceStatus.Code != "PRESENT"
            && attendanceRecord.AttendanceStatus.Code != "ATTENDED")
        || attendanceRecord.MinutesLate > 0)
    let isPerfectAttendance = sectionSessionsCount > 0
        && !hasAnyAbsenceOrLate
        && attendedOnTimeCount >= sectionSessionsCount
    where isPerfectAttendance
    orderby enrollment.Student.StudentNumber ascending, enrollment.Section.Course.Code ascending
    select new
    {
        StudentNumber = enrollment.Student.StudentNumber,
        CourseCode = enrollment.Section.Course.Code,
        SessionsCount = sectionSessionsCount
    }
);

foreach (var awardItem in perfectAttendanceAwardsQuery)
{
    Console.WriteLine($"{awardItem.StudentNumber}  {awardItem.CourseCode}  ({awardItem.SessionsCount} sessions)");
}

// q17
const string currentTermCode = "2026-SPRING";
const decimal probationGpaThreshold = 2.0m;

var atRiskStudents = db.StudentList
    .Where(student => student is not null
        && student.CurrentGpa.HasValue
        && student.CurrentGpa.Value < probationGpaThreshold
        && (student.Enrollments ?? []).Any(enrollment =>
            enrollment is not null
            && enrollment.Section?.Term?.TermCode == currentTermCode
            && enrollment.EnrollmentStatus is not null
            && enrollment.EnrollmentStatus.IsActive
            && enrollment.EnrollmentStatus.Code != "WAITLIST"))
    .Select(student =>
    {
        var totalInvoiced = (student.Invoices ?? [])
            .Where(invoice => invoice is not null)
            .Sum(invoice => (invoice.Items ?? [])
                .Where(line => line is not null)
                .Sum(line => line.LineAmount));

        var totalPaid = (student.Invoices ?? [])
            .Where(invoice => invoice is not null)
            .Sum(invoice => (invoice.Payments ?? [])
                .Where(payment => payment is not null)
                .Sum(payment => payment.Amount));

        var amountOwed = totalInvoiced - totalPaid;

        return new
        {
            StudentNumber = student.StudentNumber,
            Gpa = student.CurrentGpa!.Value,
            Debt = amountOwed
        };
    })
    .Where(studentRisk => studentRisk.Debt > 0m)
    .OrderBy(studentRisk => studentRisk.Gpa)
    .ThenByDescending(studentRisk => studentRisk.Debt)
    .ThenBy(studentRisk => studentRisk.StudentNumber)
    .ToList();

foreach (var studentRisk in atRiskStudents)
{
    Console.WriteLine($"{studentRisk.StudentNumber}  GPA {studentRisk.Gpa:0.00}  owes {studentRisk.Debt}");
}
//inquery Syntax
var atRiskStudentsQuery = (
    from student4 in db.StudentList
    where student4 is not null
        && student4.CurrentGpa.HasValue
        && student4.CurrentGpa.Value < probationGpaThreshold
        && (
            from enrollment in (student4.Enrollments ?? [])
            where enrollment is not null
                && enrollment.Section?.Term?.TermCode == currentTermCode
                && enrollment.EnrollmentStatus is not null
                && enrollment.EnrollmentStatus.IsActive
                && enrollment.EnrollmentStatus.Code != "WAITLIST"
            select enrollment
        ).Any()
    let totalInvoiced = (
        from invoice in (student4.Invoices ?? [])
        where invoice is not null
        from line in (invoice.Items ?? [])
        where line is not null
        select line.LineAmount
    ).Sum()
    let totalPaid = (
        from invoice in (student4.Invoices ?? [])
        where invoice is not null
        from payment in (invoice.Payments ?? [])
        where payment is not null
        select payment.Amount
    ).Sum()
    let amountOwed = totalInvoiced - totalPaid
    where amountOwed > 0m
    orderby student4.CurrentGpa!.Value ascending, amountOwed descending, student4.StudentNumber ascending
    select new
    {
        StudentNumber = student4.StudentNumber,
        Gpa = student4.CurrentGpa!.Value,
        Debt = amountOwed
    }
).ToList();

foreach (var studentRisk in atRiskStudentsQuery)
{
    Console.WriteLine($"{studentRisk.StudentNumber}  GPA {studentRisk.Gpa:0.00}  owes {studentRisk.Debt}");
}

//q18
var hardestCourses = db.EnrollmentList
    .Where(enrollment => enrollment is not null
        && enrollment.Section is not null
        && enrollment.Section.Term is not null
        && enrollment.Section.Term.TermCode == "2025-SPRING"
        && enrollment.Section.Course is not null
        && enrollment.FinalScore.HasValue)
    .GroupBy(enrollment => enrollment.Section.Course.Code)
    .Select(courseGroup => new
    {
        CourseCode = courseGroup.Key,
        AverageScore = courseGroup.Average(enrollment => enrollment.FinalScore!.Value),
        MinScore = courseGroup.Min(enrollment => enrollment.FinalScore!.Value),
        MaxScore = courseGroup.Max(enrollment => enrollment.FinalScore!.Value)
    })
    .OrderBy(courseStats => courseStats.AverageScore)
    .ThenBy(courseStats => courseStats.CourseCode)
    .Take(5)
    .ToList();

foreach (var courseStats in hardestCourses)
{
    Console.WriteLine($"{courseStats.CourseCode}  avg {courseStats.AverageScore:0.00}  min {courseStats.MinScore:0.00}  max {courseStats.MaxScore:0.00}");
}
//inquery Syntax
var hardestCoursesQuery = (
    from enrollment in db.EnrollmentList
    where enrollment is not null
        && enrollment.Section is not null
        && enrollment.Section.Term is not null
        && enrollment.Section.Term.TermCode == "2025-SPRING"
        && enrollment.Section.Course is not null
        && enrollment.FinalScore.HasValue
    group enrollment by enrollment.Section.Course.Code into courseGroup
    let averageScore = courseGroup.Average(enrollment => enrollment.FinalScore!.Value)
    let minScore = courseGroup.Min(enrollment => enrollment.FinalScore!.Value)
    let maxScore = courseGroup.Max(enrollment => enrollment.FinalScore!.Value)
    orderby averageScore ascending, courseGroup.Key ascending
    select new
    {
        CourseCode = courseGroup.Key,
        AverageScore = averageScore,
        MinScore = minScore,
        MaxScore = maxScore
    }
).Take(5).ToList();

foreach (var courseStats in hardestCoursesQuery)
{
    Console.WriteLine($"{courseStats.CourseCode}  avg {courseStats.AverageScore:0.00}  min {courseStats.MinScore:0.00}  max {courseStats.MaxScore:0.00}");
}

//q19

var transcriptEntries = db.EnrollmentList
    .Where(enrollment => enrollment is not null
        && enrollment.Student is not null
        && enrollment.Student.StudentNumber == "S202300178"
        && enrollment.Section is not null
        && enrollment.Section.Term is not null
        && enrollment.Section.Course is not null
        && !string.IsNullOrWhiteSpace(enrollment.FinalGrade))
    .OrderBy(enrollment => enrollment.Section.Term.TermCode)
    .ThenBy(enrollment => enrollment.Section.Course.Code)
    .Select(enrollment => new
    {
        TermCode = enrollment.Section.Term.TermCode,
        CourseCode = enrollment.Section.Course.Code,
        FinalGrade = enrollment.FinalGrade!,
        CreditHours = enrollment.Section.Course.CreditHours,
        IsPassed = enrollment.FinalScore.HasValue
            && enrollment.FinalScore.Value >= enrollment.Section.Course.PassingScore
    })
    .ToList();

foreach (var entry in transcriptEntries)
{
    Console.WriteLine($"{entry.TermCode,-12} {entry.CourseCode,-6} {entry.FinalGrade,-3} {entry.CreditHours:0}h");
}

var creditsEarned = transcriptEntries
    .Where(entry => entry.IsPassed)
    .Sum(entry => entry.CreditHours);

var lastTermStudied = transcriptEntries.Count > 0
    ? transcriptEntries.Max(entry => entry.TermCode)
    : "N/A";

Console.WriteLine($"Credits earned: {creditsEarned:0}h");
Console.WriteLine($"Last term studied: {lastTermStudied}");

//inquerysyntax


var transcriptEntriesQuery = (
    from enrollment in db.EnrollmentList
    where enrollment is not null
        && enrollment.Student is not null
        && enrollment.Student.StudentNumber == "S202300178"
        && enrollment.Section is not null
        && enrollment.Section.Term is not null
        && enrollment.Section.Course is not null
        && !string.IsNullOrWhiteSpace(enrollment.FinalGrade)
    orderby enrollment.Section.Term.TermCode ascending,
            enrollment.Section.Course.Code ascending
    select new
    {
        TermCode = enrollment.Section.Term.TermCode,
        CourseCode = enrollment.Section.Course.Code,
        FinalGrade = enrollment.FinalGrade!,
        CreditHours = enrollment.Section.Course.CreditHours,
        IsPassed = enrollment.FinalScore.HasValue
            && enrollment.FinalScore.Value >= enrollment.Section.Course.PassingScore
    }
).ToList();

foreach (var entry in transcriptEntriesQuery)
{
    Console.WriteLine($"{entry.TermCode,-12} {entry.CourseCode,-6} {entry.FinalGrade,-3} {entry.CreditHours:0}h");
}

var creditsEarnedQuery = (
    from entry in transcriptEntriesQuery
    where entry.IsPassed
    select entry.CreditHours
).Sum();

var lastTermStudiedQuery = transcriptEntriesQuery.Count > 0
    ? (
        from entry in transcriptEntriesQuery
        select entry.TermCode
    ).Max()
    : "N/A";

Console.WriteLine($"Credits earned: {creditsEarnedQuery:0}h");
Console.WriteLine($"Last term studied: {lastTermStudiedQuery}");
//q20
var coursesNeedingExtraSection = db.SectionList
    .Where(section => section is not null
        && section.Term is not null
        && section.Term.TermCode == "2026-SPRING"
        && section.Course is not null
        && section.Capacity > 0)
    .GroupBy(section => section.Course.Code)
    .Select(courseGroup => new
    {
        CourseCode = courseGroup.Key,
        SectionsCount = courseGroup.Count(),
        AllSectionsAtLeast80Percent = courseGroup.All(section =>
        {
            var enrolledCount = (section.Enrollments ?? [])
                .Count(enrollment => enrollment is not null
                    && enrollment.EnrollmentStatus is not null
                    && enrollment.EnrollmentStatus.IsActive
                    && enrollment.EnrollmentStatus.Code != "WAITLIST");

            return enrolledCount >= section.Capacity * 0.8m;
        }),
        HasWaitingStudent = courseGroup.Any(section =>
            (section.Enrollments ?? []).Any(enrollment =>
                enrollment is not null
                && enrollment.EnrollmentStatus is not null
                && (enrollment.EnrollmentStatus.Code == "WAITLIST"
                    || enrollment.WaitlistPosition.HasValue)))
    })
    .Where(courseInfo => courseInfo.AllSectionsAtLeast80Percent
        && courseInfo.HasWaitingStudent)
    .OrderByDescending(courseInfo => courseInfo.SectionsCount)
    .ThenBy(courseInfo => courseInfo.CourseCode)
    .ToList();

foreach (var courseInfo in coursesNeedingExtraSection)
{
    Console.WriteLine($"{courseInfo.CourseCode}: {courseInfo.SectionsCount} sections");
}
//inquerysynrax
var coursesNeedingExtraSectionQuery = (
    from section in db.SectionList
    where section is not null
        && section.Term is not null
        && section.Term.TermCode == "2026-SPRING"
        && section.Course is not null
        && section.Capacity > 0
    group section by section.Course.Code into courseGroup
    let sectionsCount = courseGroup.Count()
    let allSectionsAtLeast80Percent = courseGroup.All(section =>
    {
        var enrolledCount = (
            from enrollment in (section.Enrollments ?? [])
            where enrollment is not null
                && enrollment.EnrollmentStatus is not null
                && enrollment.EnrollmentStatus.IsActive
                && enrollment.EnrollmentStatus.Code != "WAITLIST"
            select enrollment
        ).Count();

        return enrolledCount >= section.Capacity * 0.8m;
    })
    let hasWaitingStudent = courseGroup.Any(section =>
        (
            from enrollment in (section.Enrollments ?? [])
            where enrollment is not null
                && enrollment.EnrollmentStatus is not null
                && (enrollment.EnrollmentStatus.Code == "WAITLIST"
                    || enrollment.WaitlistPosition.HasValue)
            select enrollment
        ).Any())
    where allSectionsAtLeast80Percent && hasWaitingStudent
    orderby sectionsCount descending, courseGroup.Key ascending
    select new
    {
        CourseCode = courseGroup.Key,
        SectionsCount = sectionsCount
    }
).ToList();

foreach (var courseInfo in coursesNeedingExtraSectionQuery)
{
    Console.WriteLine($"{courseInfo.CourseCode}: {courseInfo.SectionsCount} sections");
}
