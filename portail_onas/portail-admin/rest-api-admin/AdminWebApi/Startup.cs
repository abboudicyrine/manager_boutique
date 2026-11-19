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
using IGestionMetier.Communication;
using GestionMetier.Communication;
using IGestionMetier.PaiementDevis;
using GestionMetier.PaiementDevis;
using GMF.GestionMetierGmf.PaiementDevis;

namespace AdminWebApi {
    public class Startup {
        Timer _timer;
        Synchronisation _synchronisation;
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
            services.AddTransient<IGestionAbonnement, GestionAbonnement> ();
            services.AddTransient<IGestionClient, GestionClient> ();
            services.AddTransient<IGestionCompte, GestionCompte> ();
            services.AddTransient<IGestionEncaissement, GestionEncaissement> ();
            services.AddTransient<IGestionPaiement, GestionPaiement> ();
            services.AddTransient<IGestionFacture, GestionFacture> ();
            services.AddTransient<IGestionHistoContactPdl, GestionHistoContactPdl> ();
            services.AddTransient<IGestionHistoRoleClient, GestionHistoRoleClient> ();
            services.AddTransient<IGestionHistoReclamation, GestionHistoReclamation> ();
            services.AddTransient<IGestionPointsDeComptage, GestionPointsDeComptage> ();
            services.AddTransient<IGestionReleve, GestionReleve> ();
            services.AddTransient<IGestionTypesPrestation, GestionTypesPrestation> ();
            services.AddTransient<IGestionUtilisateur, GestionUtilisateur> ();
            services.AddTransient<IGestionSynchronisation, GestionSynchronisation> ();
            services.AddTransient<IGestionLigneFacture, GestionLigneFacture> ();
            services.AddTransient<IGestionReclamation, GestionReclamation> ();
            services.AddTransient<IGestionAdministrateur, GestionAdministrateur> ();
            services.AddScoped<IGestionBranchement, GestionBranchement> ();
            services.AddTransient<IGestionNotification, GestionNotification> ();
            services.AddScoped<IGestionBranchementNotification, GestionBranchementNotification>();
            services.AddScoped<ICommunicationService, CommunicationService>();
#if DEBUG
            services.AddScoped<ISicQuoteProvider, LocalMockSicQuoteProvider>();
#else
            services.AddScoped<ISicQuoteProvider, MongoSicQuoteProvider>();
#endif
            services.AddScoped<GestionGmfBranchement> ();
            services.AddTransient(typeof(IGestionAdminTrace<>), typeof(GestionAdminTrace<>));
            services.AddTransient<IGestionSynchronisationObject, GestionSynchronisationObject>();
            services.AddTransient<IGestionTypeSynchronisation, GestionTypeSynchronisation>();
            services.AddTransient<IGestionHistoSynchronisation, GestionHistoSynchronisation>();
            services.AddTransient<ISynchroniserEngine>(provider => {
                var settings = provider.GetRequiredService<IOptions<Settings>>();
                var logger = provider.GetRequiredService<ILogger<Synchronisation>>();
                var repo = new MongoRepository(settings);
                return new Synchronisation(repo, logger);
            });
            services.AddTransient<ISynchronisationServicePortail, SynchronisationServicePortail>();

            services.Configure<ObjetMetier.Document.DocumentStorageSettings>(Configuration.GetSection("DocumentStorage"));
            services.AddScoped<IGestionMetier.Document.IDocumentStorage, GestionMetier.Document.LocalDocumentStorage>();
            services.AddScoped<IGestionMetier.Document.ILegacyDocumentSource, GestionMetier.Document.LegacyDocumentSource>();
            services.AddScoped<IGestionMetier.Document.IDocumentService, GestionMetier.Document.DocumentService>();

            services.Configure<ObjetMetier.PaiementDevis.NuxeoSettings>(Configuration.GetSection("Nuxeo"));
            services.AddHttpClient<IGestionMetier.PaiementDevis.INuxeoDocumentClient, GestionMetier.PaiementDevis.NuxeoDocumentClient>();
            services.AddScoped<IGestionMetier.PaiementDevis.IAdminPaymentService, GestionMetier.PaiementDevis.AdminPaymentService>();

            services.AddCors (options => {
                options.AddDefaultPolicy (builder =>
                    builder.SetIsOriginAllowed (_ => true)
                    .AllowAnyMethod ()
                    .AllowAnyHeader ()
                    .AllowCredentials ());
            });

            services.AddMvc (option => option.EnableEndpointRouting = false);

            _timer = new Timer ();
            _timer.Elapsed += Timer_Elapsed;
            _timer.Interval = 2000;
            _timer.Start ();
        }

        private void Timer_Elapsed (object sender, ElapsedEventArgs e) {
            _timer.Enabled = false;
            string server = Configuration.GetSection ("MongoConnection:Server").Value;
            string dataBase = Configuration.GetSection ("MongoConnection:Database").Value;
            string user = Configuration.GetSection ("MongoConnection:User").Value;
            string password = Configuration.GetSection ("MongoConnection:Password").Value;

            _repository = new MongoRepository (server, dataBase, user, password);
            _logger.LogInformation ("Début synchro : " + DateTime.Now.ToLongTimeString ());
            _synchronisation = new Synchronisation (server, dataBase, user, password, _logger);
            try {
                _synchronisation.SynchroniserToutSelonConfig (null);
            } catch (System.Exception ex) {
                _logger.LogError ("Exception synchro : " + ex.Message + " -- StackTrace : " + ex.StackTrace);
            }
            _logger.LogInformation ("Fin synchro : " + DateTime.Now.ToLongTimeString ());
            _timer.Interval = Convert.ToInt32 (Configuration.GetSection ("FrequenceTimer").Value);
            _timer.Enabled = true;
        }

        public void Configure (IApplicationBuilder app, IHostingEnvironment env, ILogger<Startup> logger) {
            _logger = logger;

            // Check if mock is enabled
            var enableDevMock = false;
            var sicOptionsSection = Configuration.GetSection("SicOptions");
            if (sicOptionsSection.Exists())
            {
                bool.TryParse(sicOptionsSection["EnableDevPrestationMock"], out enableDevMock);
            }

            if (enableDevMock)
            {
                if (env.IsProduction())
                {
                    logger.LogCritical("SIC development mock cannot be enabled in Production.");
                    throw new InvalidOperationException("SIC development mock cannot be enabled in Production.");
                }
                else
                {
                    logger.LogWarning("DEV ONLY: SIC prestation mock enabled");
                }
            }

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
            app.UseHttpsRedirection ();
            app.UseRouting ();
            app.UseCors ();
            app.UseAuthorization ();
            app.UseEndpoints (endpoints => {
                endpoints.MapControllers ();
            });
        }
    }
}
