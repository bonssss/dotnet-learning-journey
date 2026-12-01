namespace AddsEats.Api.Models;

public record EmailMessage(
    string To, 
    string Subject, 
    string HtmlContent, 
    string TextBody 
);
