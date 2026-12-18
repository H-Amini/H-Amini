using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAuthentication("Demo")
    .AddScheme<AuthenticationSchemeOptions, DemoIdentity>("Demo", _ => { });
builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationHandler, ReadContact>();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

Contact[] contacts =
[
    new(1, "north", "alex", "Cedar Studio"),
    new(2, "north", "sam", "Juniper Books"),
    new(3, "south", "alex", "Stone Press")
];

var api = app.MapGroup("/contacts").RequireAuthorization();
api.MapGet("/", async (HttpContext context, IAuthorizationService auth) =>
{
    var visible = new List<ContactView>();
    foreach (var contact in contacts)
        if ((await auth.AuthorizeAsync(context.User, contact, ReadContact.Rule)).Succeeded)
            visible.Add(contact.View());
    return visible;
});

api.MapGet("/{id:int}", async (int id, HttpContext context, IAuthorizationService auth) =>
{
    var contact = contacts.SingleOrDefault(c => c.Id == id);
    if (contact is null || !(await auth.AuthorizeAsync(context.User, contact, ReadContact.Rule)).Succeeded)
        return Results.NotFound();
    return Results.Ok(contact.View());
});
app.Run();

public sealed record Contact(int Id, string Tenant, string Owner, string Company)
{
    public ContactView View() => new(Id, Company);
}

public sealed record ContactView(int Id, string Company);
