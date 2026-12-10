using UnityEngine;

[CreateAssetMenu(menuName = "Repository/SkillRepository")]
public class SkillRepository : ScriptableObject
{
	[SerializeField]
	SerializedDictionary<string, Skill> _skills = new SerializedDictionary<string, Skill>();

	public Skill GetSkill(string id) => _skills[id];
}
