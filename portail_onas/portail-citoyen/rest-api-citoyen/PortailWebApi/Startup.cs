using IGestionMetier.Synchronisation;
using GestionMetier.Synchronisation;
using PortailWebApi.Synchronisation;
using IGestionMetier.Branchement;
using GestionMetier.Branchement;
using GMF.GestionMetierGmf.Branchement;
using ObjetMetier.Notifications;
using IGestionMetier.Notifications;
using GestionMetier.Notifications;
using GMF.GestionMetierGmf.Notifications;
using ObjetMetier.PaiementDevis;
using IGestionMetier.PaiementDevis;
using GestionMetier.PaiementDevis;
using GMF.GestionMetierGmf.PaiementDevis;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using GestionMetier;
using GMF.GestionMetierGmf;
using IGestionMetier;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using IGestionMetier.Communication;
using GestionMetier.Communication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ObjetMetier;
using Serilog;
using Serilog.Events;

namespace PortailWebApi {
    public class Startup {
        SynchronisationOrchestrator _synchronisation;
        MongoRepository _repository;
        private Microsoft.Extensions.Logging.ILogger _logger;
        private readonly string _uploadRootPath;

        public Startup (IConfiguration configuration) {
            Configuration = configuration;
            _uploadRootPath = ResolveUploadRootPath();

            Log.Logger = new LoggerConfiguration ()
                .MinimumLevel
                .Information ()
                .WriteTo.RollingFile (Path.Combine ("logs", "log{Date}.txt"), LogEventLevel.Information)
                .CreateLogger ();

        }

        private string ResolveUploadRootPath()
        {
            var configuredPath = Configuration["DocumentStorage:RootPath"];

            if (string.IsNullOrWhiteSpace(configuredPath))
            {
                throw new InvalidOperationException(
                    "Configuration 'DocumentStorage:RootPath' is missing.");
            }

            var resolvedPath = Path.GetFullPath(configuredPath);

            Directory.CreateDirectory(resolvedPath);

            return resolvedPath;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices (IServiceCollection services) {
            services.AddMvc ();
            services.Configure<Settings> (options => {
                options.Server = Configuration.GetSection ("MongoConnection:Server").Value;
                options.Database = Configuration.GetSection ("MongoConnection:Database").Value;
                options.User = Configuration.GetSection ("MongoConnection:User").Value;
                options.Password = Configuration.GetSection ("MongoConnection:Password").Value;
                options.UploadRootPath = _uploadRootPath;
                options.EnableStartupUpsert = Configuration.GetValue<bool>("TypeBranchementSeedOptions:EnableStartupUpsert", false);
            });

            services.AddAuthentication (JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer (options => {
                    options.TokenValidationParameters = new TokenValidationParameters {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = Configuration["Jwt:Issuer"],
                    ValidAudience = Configuration["Jwt:Issuer"],
                    IssuerSigningKey = new SymmetricSecurityKey (Encoding.UTF8.GetBytes (Configuration["Jwt:Key"]))
                    };
                });

            services.AddSingleton<MongoRepository>();
            services.AddTransient<IGestionAbonnement>(p => new GestionAbonnement(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionClient>(p => new GestionClient(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionCompte>(p => new GestionCompte(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionEncaissement>(p => new GestionEncaissement(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionPaiement>(p => new GestionPaiement(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionFacture>(p => new GestionFacture(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionHistoContactPdl>(p => new GestionHistoContactPdl(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionHistoRoleClient>(p => new GestionHistoRoleClient(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionHistoReclamation>(p => new GestionHistoReclamation(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionPointsDeComptage>(p => new GestionPointsDeComptage(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionReleve>(p => new GestionReleve(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionTypesPrestation>(p => new GestionTypesPrestation(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionUtilisateur>(p => new GestionUtilisateur(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionSynchronisation>(p => new GestionSynchronisation(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionLigneFacture, GestionLigneFacture>();
            services.AddTransient<IGestionReclamation>(p => new GestionReclamation(p.GetRequiredService<MongoRepository>()));
            services.AddTransient<IGestionNotification>(p => new GestionNotification(p.GetRequiredService<MongoRepository>()));
            services.AddScoped<IGestionBranchement>(p => new GestionBranchement(
                p.GetRequiredService<MongoRepository>(),
                p.GetRequiredService<IOptions<Settings>>(),
                p.GetRequiredService<IGestionBranchementNotification>(),
                p.GetRequiredService<IGestionCodeArrondissement>()
            ));
            services.AddScoped<IGestionBranchementNotification, GestionBranchementNotification>();
            services.AddScoped<IGestionCodeArrondissement, GestionCodeArrondissement>();

            // Payment Devis dependencies
            services.AddHttpClient();
            var paymentSettings = Configuration.GetSection("PaymentProviders");
            var sicQuoteMode = paymentSettings["SicQuoteMode"] ?? "LocalMock";
            if (sicQuoteMode.Equals("Oracle", StringComparison.OrdinalIgnoreCase))
            {
                services.AddScoped<ISicQuoteProvider, MongoSicQuoteProvider>();
            }
            else
            {
                services.AddScoped<ISicQuoteProvider, LocalMockSicQuoteProvider>();
            }

            var clickToPayMode = paymentSettings["ClickToPayMode"] ?? "LocalMock";
            if (clickToPayMode.Equals("Smt", StringComparison.OrdinalIgnoreCase))
            {
                services.AddScoped<IClickToPayGateway, ClickToPayGateway>();
            }
            else
            {
                services.AddScoped<IClickToPayGateway, LocalMockClickToPayGateway>();
            }

            services.Configure<ObjetMetier.PaiementDevis.NuxeoSettings>(Configuration.GetSection("Nuxeo"));
            services.AddHttpClient<IGestionMetier.PaiementDevis.INuxeoDocumentClient, GestionMetier.PaiementDevis.NuxeoDocumentClient>();

            services.AddScoped<IGestionGmfFacilitePaiement, GestionGmfFacilitePaiement>();
            services.AddScoped<IPaiementDevisService, GestionPaiementDevis>();
            services.AddScoped<ICommunicationService, CommunicationService>();

            services.Configure<ObjetMetier.Document.DocumentStorageSettings>(Configuration.GetSection("DocumentStorage"));
            services.AddScoped<IGestionMetier.Document.IDocumentStorage, GestionMetier.Document.LocalDocumentStorage>();
            services.AddScoped<IGestionMetier.Document.ILegacyDocumentSource, GestionMetier.Document.LegacyDocumentSource>();
            services.AddScoped<IGestionMetier.Document.IDocumentService, GestionMetier.Document.DocumentService>();


            services.AddCors (options => {
                options.AddDefaultPolicy (builder =>
                    builder.SetIsOriginAllowed (_ => true)
                    .AllowAnyMethod ()
                    .AllowAnyHeader ()
                    .AllowCredentials ());
            });

            services.AddMvc (option => option.EnableEndpointRouting = false);

            
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure (IApplicationBuilder app, IHostingEnvironment env, ILogger<Startup> logger) {
            _logger = logger;

            if (env.IsDevelopment ()) {
                app.UseDeveloperExceptionPage ();
            }

            app.Use (async (context, next) => {
                await next ();

                // If there's no available file and the request doesn't contain an extension, we're probably trying to access a page.
                // Rewrite request to use app root
                if (context.Response.StatusCode == 404 && !Path.HasExtension (context.Request.Path.Value) &&
                    !context.Request.Path.Value.StartsWith ("/api") &&
                    !context.Request.Path.Value.StartsWith ("/docs")) {
                    context.Request.Path = "/index.html";
                    context.Response.StatusCode = 200; // Make sure we update the status code, otherwise it returns 404
                    await next ();
                }
            });


            app.UseDefaultFiles ();
            app.UseForwardedHeaders (new ForwardedHeadersOptions {
                ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
            });
            app.UseAuthentication ();
            app.UseStaticFiles ();
            
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(_uploadRootPath),
                RequestPath = "/uploads"
            });

            app.UseHttpsRedirection ();
            app.UseRouting ();
            app.UseCors ();
            app.UseAuthorization ();
            app.UseMiddleware<AuthenticationMiddleware>();
            app.UseEndpoints (endpoints => {
                endpoints.MapControllers ();
            });

            using (var serviceScope = app.ApplicationServices.GetRequiredService<IServiceScopeFactory>().CreateScope())
            {
                var service = serviceScope.ServiceProvider.GetService<IGestionCodeArrondissement>();
                if (service != null)
                {
                    try
                    {
                        logger.LogInformation("Starting CodeArrondissement seed synchronization...");
                        service.SynchronizeTestSeedsAsync().GetAwaiter().GetResult();
                        logger.LogInformation("CodeArrondissement seed synchronization completed successfully.");
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "An error occurred during CodeArrondissement seed synchronization.");
                        throw;
                    }
                }
                else
                {
                    logger.LogWarning("IGestionCodeArrondissement service could not be resolved for seeding.");
                }
            }
        }
    }
}