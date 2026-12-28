using System;
using System.Text.RegularExpressions;

namespace CapyCursor
{
    // 造型只描述角色。眼神、动作时机和朝向由本地姿态驱动，所有造型共用。
    internal static class PetDesign
    {
        const string Species = "capybara|cat|bunny|panda|redpanda|corgi|shiba|penguin|fox|bear|bee";
        const string Patterns = "solid|pudding|panda|tabby|calico|shiba|bee";
        const string Toppers = "tangerine|towel|duck|strawberry|dango|cherry|gold|sakura|crown|halo|bow|leaf|star|antenna|none";

        internal static string SculptPrompt(int persona = 0)
        {
            string tone = persona == 1
                ? I18n.T("介绍时简短直接，不加寒暄。\n", "Use a concise, direct introduction.\n")
                : I18n.T("介绍时温暖亲切，有一点俏皮。\n", "Use a warm, gently playful introduction.\n");
            return tone + I18n.T(
                "为用户设计一只可以在桌面活动的原创 3D 小伙伴。保留指定的动物、颜色、名字和性格，挑最接近的可用体型、花纹和一件头饰。缩到图标大小仍要认得出它。腹部、前爪和身体要有明暗层次，深色眼睛周围留亮，腮红柔和，头饰不挡眼。\n" +
                "同一个角色会在本机完成整套动作。拖动鼠标时它留在原地，眼睛先追，头轻轻转，眼里有两点亮光，前爪收在下巴旁，微微张嘴，像在期盼你把东西递给它。贴边只探头，召唤或回边时跑动，提起时慌张蹬腿，放下回弹，还会眨眼、打盹、思考、抱瓜。不要把这些动作画死在花纹里或写进名字、人设。\n" +
                "先用一句简短中文介绍它。最后单独一行按下面格式输出唯一的造型。枚举只选一个英文值，颜色用六位十六进制数字，不带井号。name 是昵称，sub 是简短外形描述，persona 只写一句说话性格。不要加代码围栏、脚本、额外字段、任务或提醒标记。\n",
                "Design one original animated 3D desktop companion. Preserve the requested animal, colors, name and personality. Pick the closest supported species, pattern and one topper. Make the silhouette clear at icon size. Separate the belly, paws and coat by value. Keep the dark eyes readable, cheeks soft and headwear clear of the face.\n" +
                "One consistent character performs every motion locally. During a mouse drag it stays planted, its eyes track first, its head follows gently, and it looks up hopefully with double catchlights, little paws tucked under its chin and a tiny open mouth. It peeks from the edge, runs on recall and return, squirms when lifted, bounces on landing, blinks, naps, thinks and hugs a melon. Keep poses out of permanent markings, the name and personality.\n" +
                "Write one short introduction in English, then exactly one design tag on its own final line. Choose one value per enum. Colors are six hex digits without #. Use a nickname for name, a short visual description for sub and one sentence of conversational personality for persona. No code fences, scripts, extra fields, tasks or reminders.\n") +
                "[[PET_SPEC:{\"name\":\"...\",\"sub\":\"...\",\"species\":\"" + Species +
                "\",\"pattern\":\"" + Patterns + "\",\"topper\":\"" + Toppers +
                "\",\"body\":\"RRGGBB\",\"belly\":\"RRGGBB\",\"accent\":\"RRGGBB\",\"blush\":\"RRGGBB\",\"persona\":\"...\"}]]";
        }

        internal static bool IsRequest(string text, bool inDesigner = false)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            string s = text.Trim();
            // 只认直接请求，引用、翻译、用法咨询中的动词不能触发换装。
            if (Regex.IsMatch(s, @"^(?:请|麻烦|帮我)?(?:翻译|解释|总结|润色|分析)|^(?:please )?(?:translate|explain|summarize|how (?:can|do) i)\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) return false;
            if (inDesigner) return true;
            if (Regex.IsMatch(s, @"(?:造型|桌宠|新宠|桌面宠物)(?:的)?(?:怎么|如何|功能|步骤|流程|方法|教程|提示词|入口|是什么)|\bdesktop pet (?:tutorial|instructions|prompt|guide)\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) return false;
            return Regex.IsMatch(s,
                @"^(?:请|麻烦|能不能|可以)?(?:帮我|给我|为我|我想|我要)?(?:再)?(?:(?:捏|设计|做|创建|生成|换)(?:一只|个|一个|一款)?(?:新)?(?:桌宠|桌面宠物|宠物造型|造型)|捏(?:一只|新宠)|(?:设计|制作)(?:一只|一个)[^，。！？\r\n]{1,16}桌宠)") ||
                Regex.IsMatch(s, @"^(?:(?:can|could|would) you )?(?:please )?(?:design|create|make|sculpt) (?:me )?(?:(?:a|an|my) )?(?:new )?(?:3d )?(?:desktop pet|pet look)\b",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        static bool Choice(string list, string value)
        {
            return !string.IsNullOrWhiteSpace(value) && !value.Contains("|") &&
                ("|" + list + "|").IndexOf("|" + value.Trim() + "|", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static PetSpec ReadRecipe(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || json.Length > 4096 || json[0] != '{' || !json.EndsWith("}", StringComparison.Ordinal)) return null;
            JsonValue recipe = JsonValue.Parse(json);
            if (recipe == null || recipe.Kind != JsonKind.Object) return null;
            string name = recipe.GetString("name"), species = recipe.GetString("species");
            string pattern = recipe.GetString("pattern", "solid"), topper = recipe.GetString("topper", "none");
            if (string.IsNullOrWhiteSpace(name) || name == "..." || !Choice(Species, species) ||
                !Choice(Patterns, pattern) || !Choice(Toppers, topper)) return null;
            int body = PetSpec.ParseHexColor(recipe.GetString("body"), -1);
            int belly = PetSpec.ParseHexColor(recipe.GetString("belly", "FFF7E8"), -1);
            int accent = PetSpec.ParseHexColor(recipe.GetString("accent", "FA8B28"), -1);
            int blush = PetSpec.ParseHexColor(recipe.GetString("blush", "FF9098"), -1);
            if (body < 0 || belly < 0 || accent < 0 || blush < 0) return null;
            return PetSpec.FromAiRecipe(name, recipe.GetString("sub"), species, pattern, topper,
                body, belly, accent, blush, PetSpec.SanitizeSingleLine(recipe.GetString("persona"), 240, ""));
        }

        // 顺序和 SpriteActions.Frame 对应。绘图平台仅收到一张图的请求。
        internal static string DrawingPrompt(string brief)
        {
            return "One square 3x3 character sprite sheet, exactly nine equal cells, same original small desktop pet in every cell. " +
                "Character brief: " + (brief ?? "").Trim() + ". " +
                "Keep identical colors, markings, headwear, face, scale and foot baseline. A clear, warm storybook silhouette, clean dark outline, three-quarter view facing RIGHT. " +
                "Top row from left: relaxed standing with open eyes, running stride extended, running stride tucked. " +
                "Middle row: three still, hopeful poses with sparkling wide eyes, two catchlights, pink cheeks, tiny open mouth, both paws under chin. Look up-right, then straight right, then down-right. " +
                "Bottom row: lifted and squirming with dangling feet and startled eyes, curious peek with paws raised beside cheeks, asleep with eyes closed. " +
                "Center one complete pet in each cell with 12% pure white margins on every side. Flat white background, no grid lines, clipping, shadows, scenery, hands, text, numbers or watermarks.";
        }
    }
}
