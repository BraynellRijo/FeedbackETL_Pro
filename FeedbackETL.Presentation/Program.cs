/// <summary>Punto de entrada API para la capa de presentación de FeedbackETL (actualmente un scaffold, no conectado a la solución).</summary>
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
