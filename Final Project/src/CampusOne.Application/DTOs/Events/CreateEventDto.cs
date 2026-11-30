namespace CampusOne.Application.DTOs;

public class CreateEventDto : EventInputDto
{
    public bool PublishImmediately { get; set; }
}