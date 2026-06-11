using System;

namespace MyServer.Models
{
    public class Feedback
    {
        public int FeedbackId { get; set; }     // feedback_id
        public int ImageId { get; set; }        // image_id
        public int Rating { get; set; }         // rating
        public string Opinion { get; set; }     // opinion
        public DateTime CreatedAt { get; set; } // created_at
    }
}