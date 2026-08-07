namespace FeedbackETL.Data.OperationalStore.Oltp.Entities;

/// <summary>Representa un cliente que ha enviado un feedback.</summary>
public class Customer
{
    /// <summary>Clave primaria.</summary>
    public int Id { get; set; }

    /// <summary>Nombre completo del cliente.</summary>
    public string Name { get; set; }

    /// <summary>Dirección de correo electrónico del cliente.</summary>
    public string Email { get; set; }

    /// <summary>Propiedad de navegación: feedbacks enviados por este cliente.</summary>
    public ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();
}