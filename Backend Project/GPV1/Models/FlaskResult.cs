using System.Collections.Generic;

public class FlaskResult
{
    public List<FlaskMatch> Results { get; set; }
}

public class FlaskMatch
{
    public int lost_user { get; set; }
    public int lost_item_id { get; set; }
    public int found_user { get; set; }
    public int found_item_id { get; set; }
    public float time_similarity { get; set; }
    public float location_similarity { get; set; }
}