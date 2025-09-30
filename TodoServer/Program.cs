using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace TaskApi;



public class Program
{
    public enum TaskSortOption
    {
        CreatedAtDesc,
        TitleAsc,
    }

    public static void Main(String[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        builder.Services.AddDbContext<TaskDb>(opt => { opt.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")); });
        builder.Services.AddDatabaseDeveloperPageExceptionFilter();
        builder.Services.AddOpenApi();
        builder.Services.AddCors(options =>
        {
            options.AddPolicy("AllowVueDev", policy =>
            {
                policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
            });
        });


        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddOpenApiDocument(
            config =>
            {
                config.DocumentName = "TaskApi";
                config.Title = "TaskAPI v1";
                config.Version = "v1";
            }
        );


        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.UseOpenApi();
            app.UseSwaggerUi(config =>
            {
                config.DocumentTitle = "TaskAPI";
                config.Path = "/swagger";
                config.DocumentPath = "/swagger/{documentName}/swagger.json";
                config.DocExpansion = "list";
            });
            app.MapOpenApi();
        }
        app.UseCors("AllowVueDev");
        app.UseHttpsRedirection();



        app.MapGet("/taskitems", async (
            TaskDb db,
            TaskSortOption sortBy = TaskSortOption.CreatedAtDesc,
            string? status = null,
            int page = 1,
            int pageSize = 20
            ) =>
        {
            var query = db.Tasks.AsQueryable();
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(t => t.Status == status);
            }
            query = sortBy switch
            {
                TaskSortOption.CreatedAtDesc => query.OrderByDescending(t => t.CreatedAt),
                TaskSortOption.TitleAsc => query.OrderBy(t => t.Title),
                _ => query.OrderByDescending(t => t.CreatedAt),
            };

            var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
            return Results.Ok(items);
        });

        app.MapGet("/taskitems/{id}", async (int id, TaskDb db) =>
            await db.Tasks.FindAsync(id)
            is Task task ? Results.Ok(task) : Results.NotFound()
        );

        app.MapPost("/taskitems", async (Task task, TaskDb db) =>
        {
            db.Tasks.Add(task);
            task.CreatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Results.Created($"/taskitems/{task.Id}", task);
        });

        app.MapPut("/taskitems/{id}", async (int id, Task inputTask, TaskDb db) =>
        {
            var task = await db.Tasks.FindAsync(id);
            if (task is null) return Results.NotFound();
            task.Title = inputTask.Title;
            task.Owner = inputTask.Owner;
            if (inputTask.Status == "IP" && (inputTask.Owner is null || inputTask.Owner == ""))
            {
                inputTask.Status = "PND";
            }
            task.Status = inputTask.Status;
            task.Content = inputTask.Content;
            await db.SaveChangesAsync();
            return Results.Created($"/taskitems/{task.Id}", task);
        });

        app.MapDelete("/taskitems/{id}", async (int id, TaskDb db) =>
        {
            if (await db.Tasks.FindAsync(id) is Task task)
            {
                db.Tasks.Remove(task);
                await db.SaveChangesAsync();
                return Results.NoContent();
            }
            return Results.NotFound();
        });

        app.Run();


    }
}