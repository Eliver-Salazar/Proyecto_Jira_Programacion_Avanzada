using System.Web.Mvc;
using Autofac;
using Autofac.Integration.Mvc;
using JiraClone_EF6.Application.Interfaces;
using JiraClone_EF6.Application.Services;
using JiraClone_EF6.Domain.Interfaces;
using JiraClone_EF6.Infrastructure;
using JiraClone_EF6.Infrastructure.Repositories;

namespace JiraClone_EF6.Web
{
    /// <summary>
    /// Configura los controladores y las dependencias de la aplicación.
    /// </summary>
    public static class DependencyConfig
    {
        public static void RegisterDependencies()
        {
            var builder = new ContainerBuilder();

            // Registra los controladores MVC.
            builder.RegisterControllers(typeof(MvcApplication).Assembly);

            // Comparte el contexto funcional durante la solicitud HTTP.
            // Autofac lo libera al finalizarla.
            builder.RegisterType<JiraCloneDBEntities1>()
                .AsSelf()
                .InstancePerRequest();

            builder.RegisterType<DashboardRepository>().As<IDashboardRepository>().InstancePerRequest();
            builder.RegisterType<DashboardService>().As<IDashboardService>().InstancePerRequest();

            // Repositorio de consultas de proyectos.
            builder.RegisterType<ProjectRepository>()
                .As<IProjectRepository>()
                .InstancePerRequest();

            // Repositorio de comprobación de acceso.
            builder.RegisterType<ProjectAccessRepository>()
                .As<IProjectAccessRepository>()
                .InstancePerRequest();

            // Servicio compartido de autorización de lectura.
            builder.RegisterType<ProjectAccessService>()
                .As<IProjectAccessService>()
                .InstancePerRequest();

            // Servicio del módulo de proyectos.
            // Comparte las dependencias registradas para la solicitud actual.
            builder.RegisterType<ProjectService>()
                .As<IProjectService>()
                .InstancePerRequest();

            // Administración de miembros por proyecto.
            builder.RegisterType<ProjectMemberRepository>()
                .As<IProjectMemberRepository>()
                .InstancePerRequest();

            builder.RegisterType<ProjectMemberService>()
                .As<IProjectMemberService>()
                .InstancePerRequest();

            // Repositorio y servicio de tableros.
            builder.RegisterType<BoardRepository>()
                .As<IBoardRepository>()
                .InstancePerRequest();

            builder.RegisterType<BoardService>()
                .As<IBoardService>()
                .InstancePerRequest();

            // Configuración de columnas y estados.
            builder.RegisterType<BoardColumnRepository>()
                .As<IBoardColumnRepository>()
                .InstancePerRequest();

            builder.RegisterType<BoardColumnService>()
                .As<IBoardColumnService>()
                .InstancePerRequest();


            // Lectura y movimiento de tarjetas.
            builder.RegisterType<BoardCardRepository>()
                .As<IBoardCardRepository>()
                .InstancePerRequest();

            // Gestión de transacciones del tablero.
            builder.RegisterType<BoardTransactionFactory>()
                .As<IBoardTransactionFactory>()
                .InstancePerRequest();

            // Servicio de movimiento de tarjetas.
            builder.RegisterType<BoardCardService>()
                .As<IBoardCardService>()
                .InstancePerRequest();

            // Visualización del tablero.
            builder.RegisterType<BoardViewService>()
                .As<IBoardViewService>()
                .InstancePerRequest();


            // Repositorio y servicio de comentarios.
            builder.RegisterType<IssueCommentRepository>()
                .As<IIssueCommentRepository>()
                .InstancePerRequest();

            builder.RegisterType<IssueCommentService>()
                .As<IIssueCommentService>()
                .InstancePerRequest();

            // Módulo de tareas (Carlos): repositorios.
            builder.RegisterType<IssueRepository>()
                .As<IIssueRepository>()
                .InstancePerRequest();

            builder.RegisterType<IssueCatalogRepository>()
                .As<IIssueCatalogRepository>()
                .InstancePerRequest();

            // Módulo de tareas (Carlos): consultas, creación y transiciones.
            // IIssueWorkflowService también lo consume el módulo de tableros.
            builder.RegisterType<IssueService>()
                .As<IIssueService>()
                .As<IIssueReadService>()
                .InstancePerRequest();

            builder.RegisterType<IssueWorkflowService>()
                .As<IIssueWorkflowService>()
                .InstancePerRequest();

            // Colaboración y seguimiento (Raquel).
            builder.RegisterType<CollaborationRepository>().As<ICollaborationRepository>().InstancePerRequest();
            builder.RegisterType<CollaborationService>().AsSelf().InstancePerRequest();

            // Identity continúa administrado mediante OWIN.
            var container = builder.Build();

            DependencyResolver.SetResolver(
                new AutofacDependencyResolver(container));
        }
    }
}