var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddProject<Projects.OidcLogin>("oidclogin")
                 .WithUrl("/scalar", "Scalar UI");
var frontend = builder.AddViteApp("frontend", "../../front", "start")
    .WithNpm(false)
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = 4200;
        endpoint.TargetPort = 4200;
        endpoint.IsProxied = false;
    })
    .WithReference(api);
builder.Build().Run();
