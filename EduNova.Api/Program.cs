using System.Data;
using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Npgsql;
using NpgsqlTypes;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);
var frontend = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "frontend"));
if (!Directory.Exists(frontend)) throw new InvalidOperationException("The frontend folder must be next to EduNova.Api.");
var password = Environment.GetEnvironmentVariable("EDUNOVA_PASSWORD");
if (string.IsNullOrWhiteSpace(password)) throw new InvalidOperationException("Set EDUNOVA_PASSWORD before running.");
var connection = builder.Configuration.GetConnectionString("EduNova") ?? throw new InvalidOperationException("Database connection is missing.");
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o => {
    o.Cookie.Name = "EduNova.Session"; o.Cookie.HttpOnly = true; o.Cookie.SameSite = SameSiteMode.Strict; o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    o.ExpireTimeSpan = TimeSpan.FromHours(2); o.SlidingExpiration = true;
    o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = 403; return Task.CompletedTask; };
});
builder.Services.AddAuthorization();
var app = builder.Build();
app.Use(async (ctx,next) => {
    if(ctx.Request.Path.StartsWithSegments("/api")) {
        ctx.Response.Headers.CacheControl = "no-store";
        if(!HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method)) {
            var origin = ctx.Request.Headers.Origin.ToString();
            if(ctx.Request.Headers["Sec-Fetch-Site"] == "cross-site" || (origin.Length>0 && !string.Equals(origin,$"{ctx.Request.Scheme}://{ctx.Request.Host}",StringComparison.OrdinalIgnoreCase))) {ctx.Response.StatusCode=403;return;}
        }
    }
    try { await next(); }
    catch(PostgresException ex) when(!ctx.Response.HasStarted) {
        app.Logger.LogWarning("SQL error {Number}",ex.SqlState);
        var (code,message)=ex.SqlState switch { "23505" => (409,"This ID already exists."), "23503" => (409,"This record is linked to another record. Check related students, courses, enrollments or grades before changing it."), _ => (503,"Database operation failed. Check SQL Server and database setup.") };
        ctx.Response.StatusCode=code; await ctx.Response.WriteAsJsonAsync(new {error=message});
    }
    catch(ArgumentException ex) when(!ctx.Response.HasStarted) {ctx.Response.StatusCode=400;await ctx.Response.WriteAsJsonAsync(new {error=ex.Message});}
});
var provider = new PhysicalFileProvider(frontend);
app.UseDefaultFiles(new DefaultFilesOptions { FileProvider=provider });
app.UseStaticFiles(new StaticFileOptions { FileProvider=provider });
app.UseAuthentication(); app.UseAuthorization();
app.MapPost("/api/auth/login", async (LoginRequest input,HttpContext ctx) => {
    bool match=CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(input.Password??"")),SHA256.HashData(Encoding.UTF8.GetBytes(password)));
    if(input.Username!="admin"||!match) return Results.Unauthorized();
    await ctx.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.Name,"admin")},CookieAuthenticationDefaults.AuthenticationScheme)));
    return Results.NoContent();
});
app.MapPost("/api/auth/logout",async (HttpContext ctx)=>{await ctx.SignOutAsync();return Results.NoContent();}).RequireAuthorization();
var tables = new Dictionary<string,TableSpec>(StringComparer.OrdinalIgnoreCase) {
    ["students"] = new("Students",new[]{"Student_ID"},new[]{new Field("Student_ID",NpgsqlDbType.Varchar,50),new Field("Student_Name",NpgsqlDbType.Varchar,150),new Field("Date_of_Birth",NpgsqlDbType.Date),new Field("Email",NpgsqlDbType.Varchar,150,false),new Field("Phone_Number",NpgsqlDbType.Varchar,30,false)}),
    ["courses"] = new("Courses",new[]{"Course_ID"},new[]{new Field("Course_ID",NpgsqlDbType.Varchar,50),new Field("Course_Name",NpgsqlDbType.Varchar,150),new Field("Duration_Weeks",NpgsqlDbType.Integer),new Field("Fee",NpgsqlDbType.Numeric)}),
    ["enrollments"] = new("Enrollments",new[]{"Enrollment_ID"},new[]{new Field("Enrollment_ID",NpgsqlDbType.Varchar,50),new Field("Student_ID",NpgsqlDbType.Varchar,50),new Field("Course_ID",NpgsqlDbType.Varchar,50),new Field("Enrollment_Date",NpgsqlDbType.Date)}),
    ["grades"] = new("Grades",new[]{"Enrollment_ID","Course_ID"},new[]{new Field("Enrollment_ID",NpgsqlDbType.Varchar,50),new Field("Course_ID",NpgsqlDbType.Varchar,50),new Field("Grade",NpgsqlDbType.Varchar,50)})
};
var api=app.MapGroup("/api").RequireAuthorization();
api.MapGet("/dashboard",async()=>{
    await using var db=new NpgsqlConnection(connection);await db.OpenAsync();
    var totals=new Dictionary<string,int>();foreach(var (k,t) in tables){await using var cmd=new NpgsqlCommand($"SELECT COUNT(*) FROM public.{Q(t.Name)}",db);totals[k]=Convert.ToInt32(await cmd.ExecuteScalarAsync());}
    var first=new DateTime(DateTime.Today.Year,DateTime.Today.Month,1).AddMonths(-5);
    var monthly=new List<object>();for(int i=0;i<6;i++){var start=first.AddMonths(i);await using var cmd=new NpgsqlCommand("SELECT COUNT(*) FROM public.\"Enrollments\" WHERE \"Enrollment_Date\">=@start AND \"Enrollment_Date\"<@end",db);cmd.Parameters.Add("@start",NpgsqlDbType.Date).Value=start;cmd.Parameters.Add("@end",NpgsqlDbType.Date).Value=start.AddMonths(1);monthly.Add(new {month=start.ToString("MMM yy",CultureInfo.InvariantCulture),count=Convert.ToInt32(await cmd.ExecuteScalarAsync())});}
    var grades=new List<object>();await using(var cmd=new NpgsqlCommand("SELECT \"Grade\",COUNT(*) FROM public.\"Grades\" GROUP BY \"Grade\" ORDER BY \"Grade\"",db))await using(var rd=await cmd.ExecuteReaderAsync()){while(await rd.ReadAsync())grades.Add(new {grade=rd.GetString(0),count=Convert.ToInt32(rd.GetValue(1))});}
    var recent=new List<object>();await using(var cmd=new NpgsqlCommand("SELECT s.\"Student_Name\",c.\"Course_Name\",e.\"Enrollment_Date\" FROM public.\"Enrollments\" e JOIN public.\"Students\" s ON s.\"Student_ID\"=e.\"Student_ID\" JOIN public.\"Courses\" c ON c.\"Course_ID\"=e.\"Course_ID\" ORDER BY e.\"Enrollment_Date\" DESC,e.\"Enrollment_ID\" DESC LIMIT 5",db))await using(var rd=await cmd.ExecuteReaderAsync()){while(await rd.ReadAsync())recent.Add(new {studentName=rd.GetString(0),courseName=rd.GetString(1),enrollmentDate=rd.GetDateTime(2).ToString("yyyy-MM-dd")});}
    return Results.Ok(new {totals,monthlyEnrollments=monthly,gradeDistribution=grades,recentEnrollments=recent});
});
api.MapGet("/{resource}",async(string resource)=>{
    if(!tables.TryGetValue(resource,out var spec))return Results.NotFound();
    await using var db=new NpgsqlConnection(connection);await db.OpenAsync();
    await using var cmd=new NpgsqlCommand($"SELECT {string.Join(",",spec.Fields.Select(f=>Q(f.Name)))} FROM public.{Q(spec.Name)} ORDER BY {string.Join(",",spec.Keys.Select(Q))}",db);
    await using var rd=await cmd.ExecuteReaderAsync();var rows=new List<Dictionary<string,object?>>();while(await rd.ReadAsync()){var row=new Dictionary<string,object?>();for(int i=0;i<rd.FieldCount;i++){var v=rd.GetValue(i);row[rd.GetName(i)]=v is DBNull?null:v is DateTime dt?dt.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture):v;}rows.Add(row);}return Results.Ok(rows);
});
api.MapMethods("/{resource}",new[]{"POST","PUT","DELETE"},async(string resource,HttpContext ctx)=>{
    if(!tables.TryGetValue(resource,out var spec))return Results.NotFound();
    Dictionary<string,string?>? input;try{input=await ctx.Request.ReadFromJsonAsync<Dictionary<string,string?>>();}catch(JsonException){return Results.BadRequest(new {error="Invalid request."});}if(input is null)return Results.BadRequest(new {error="Missing record."});
    var method=ctx.Request.Method;var fields=method=="DELETE"?spec.Fields.Where(f=>spec.Keys.Contains(f.Name)).ToArray():spec.Fields;
    await using var db=new NpgsqlConnection(connection);await db.OpenAsync();await using var cmd=db.CreateCommand();
    foreach(var f in fields){input.TryGetValue(f.Name,out var raw);var value=Validate(f,raw);var p=cmd.Parameters.Add("@"+f.Name,f.Type);if(f.Size>0)p.Size=f.Size;if(f.Type==NpgsqlDbType.Numeric){p.Precision=12;p.Scale=2;}p.Value=value;}
    var where=string.Join(" AND ",spec.Keys.Select(k=>$"{Q(k)}=@{k}"));
    cmd.CommandText=method switch {"POST"=>$"INSERT INTO public.{Q(spec.Name)} ({string.Join(",",fields.Select(f=>Q(f.Name)))}) VALUES ({string.Join(",",fields.Select(f=>"@"+f.Name))})", "PUT"=>$"UPDATE public.{Q(spec.Name)} SET {string.Join(",",fields.Where(f=>!spec.Keys.Contains(f.Name)).Select(f=>$"{Q(f.Name)}=@{f.Name}"))} WHERE {where}", _=>$"DELETE FROM public.{Q(spec.Name)} WHERE {where}"};
    if(resource=="grades"&&method!="DELETE") {await using var check=new NpgsqlCommand("SELECT COUNT(*) FROM public.\"Enrollments\" WHERE \"Enrollment_ID\"=@id AND \"Course_ID\"=@course",db);check.Parameters.Add("@id",NpgsqlDbType.Varchar,50).Value=input["Enrollment_ID"]!;check.Parameters.Add("@course",NpgsqlDbType.Varchar,50).Value=input["Course_ID"]!;if(Convert.ToInt32(await check.ExecuteScalarAsync()) ==0)return Results.BadRequest(new {error="The course must match the selected enrollment."});}
    if(resource=="enrollments"&&method=="PUT"){await using var check=new NpgsqlCommand("SELECT COUNT(*) FROM public.\"Grades\" WHERE \"Enrollment_ID\"=@id AND \"Course_ID\"<>@course",db);check.Parameters.Add("@id",NpgsqlDbType.Varchar,50).Value=input["Enrollment_ID"]!;check.Parameters.Add("@course",NpgsqlDbType.Varchar,50).Value=input["Course_ID"]!;if(Convert.ToInt32(await check.ExecuteScalarAsync())>0)return Results.Conflict(new {error="Remove or correct the existing grade before changing the enrollment course."});}
    var affected=await cmd.ExecuteNonQueryAsync();return affected==0?Results.NotFound(new {error="Record not found."}):Results.NoContent();
});
app.Run();
static string Q(string value)=>"\""+value+"\""; // Only internal, whitelisted table and column names are used.
static object Validate(Field field,string? value){var v=value?.Trim();if(string.IsNullOrEmpty(v)){if(field.Required)throw new ArgumentException(field.Name.Replace('_',' ')+" is required.");return DBNull.Value;}
    if(field.Type==NpgsqlDbType.Date){if(!DateTime.TryParseExact(v,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var dt))throw new ArgumentException("Enter a valid date.");if(field.Name=="Date_of_Birth"&&dt>DateTime.Today)throw new ArgumentException("Birth date cannot be in the future.");return dt;}
    if(field.Type==NpgsqlDbType.Integer){if(!int.TryParse(v,out int n)||n<1)throw new ArgumentException("Duration must be a positive whole number.");return n;}
    if(field.Type==NpgsqlDbType.Numeric){if(!decimal.TryParse(v,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var n)||n<0||n>9999999999.99m||decimal.Round(n,2)!=n)throw new ArgumentException("Enter a valid non-negative fee (up to two decimal places).");return n;}
    if(v.Length>field.Size)throw new ArgumentException(field.Name.Replace('_',' ')+" is too long.");
    if(field.Name=="Email"&&!System.Net.Mail.MailAddress.TryCreate(v,out _))throw new ArgumentException("Enter a valid email address.");
    if(field.Name=="Grade"&&!new[]{"Distinction","Second Upper","Second Lower","Pass","Resit"}.Contains(v))throw new ArgumentException("Choose a valid grade.");return v;
}
record LoginRequest(string? Username,string? Password);
record Field(string Name,NpgsqlDbType Type,int Size=0,bool Required=true);
record TableSpec(string Name,string[] Keys,Field[] Fields);

