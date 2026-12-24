using CasaEngine.Framework.Materials.Runtime;
using CasaEngine.Framework.Rendering.Models;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>Shows the aura of one fighter: one model per form, and the trail of a fighter that moves.</summary>
public sealed class FighterAuraView
{
    private readonly AuraSettings _settings;
    private readonly AuraMotion _motion;
    private readonly Part _moving, _trail, _upright;
    private AuraForm _shown;
    private Quaternion _heading = Quaternion.Identity;

    public FighterAuraView(World world, KiAttackAssets assets, AuraSettings settings, FighterKiAttackStats stats, Random random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(stats);
        _settings = settings;
        _motion = new AuraMotion(settings, stats, random);
        Guid material = assets.AuraMaterials[stats.AuraColor];
        _moving = new Part(world, "aura-motion", assets.AuraMotionModel, material);
        _trail = new Part(world, "aura-trail", assets.AuraTrailModel, material);
        _upright = new Part(world, "aura-upright", assets.AuraUprightModel, material);
    }

    /// <summary>What it is made of, to draw between two steps like the fighter.</summary>
    public IEnumerable<Entity> Entities => [_moving.Entity, _trail.Entity, _upright.Entity];

    public AuraForm Form => _motion.Form;

    /// <param name="isLit">The fighter has its aura.</param>
    /// <param name="movement">Where the fighter goes; zero when it stays.</param>
    public void Update(bool isLit, Vector3 movement, float seconds)
    {
        bool isMoving = movement != Vector3.Zero;
        // An aura that fades keeps its last heading.
        if (isLit && isMoving)
            _heading = Heading(movement);
        _motion.Update(isLit, isMoving, seconds);
    }

    /// <summary>The start of an advanced attack.</summary>
    public void Pulse() => _motion.Pulse();

    /// <param name="ground">The ground point of the fighter, after it moved.</param>
    public void Place(Vector3 ground)
    {
        AuraForm form = _motion.Form;
        bool isNew = form != _shown;
        _shown = form;
        bool isMoving = form == AuraForm.Motion;
        _moving.Entity.IsVisible = isMoving;
        _upright.Entity.IsVisible = form == AuraForm.Upright;
        bool hadTrail = _trail.Entity.IsVisible;
        _trail.Entity.IsVisible = isMoving && _motion.TrailLength > 0;
        if (form == AuraForm.None)
            return;

        Vector3 center = ground + Vector3.UnitY * _motion.Shape.Height;
        float turn = MathHelper.ToRadians(_motion.TurnDegrees);
        if (isMoving)
        {
            // The models of this form point forward, along -Z.
            Quaternion orientation = _heading * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, turn);
            _moving.Show(center, orientation, new Vector3(_motion.Width, _motion.Width, _motion.Length), _motion.Brightness, isNew);
            if (_trail.Entity.IsVisible)
                _trail.Show(center, orientation, new Vector3(_motion.Width, _motion.Width, _motion.TrailLength), _settings.TrailBrightness, !hadTrail);
        }
        else
        {
            _upright.Show(center, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -turn),
                new Vector3(_motion.Width, _motion.Length, _motion.Width), _motion.Brightness, isNew);
        }
    }

    /// <summary>Hides it at once: before a scene, or when the fighter leaves the battle.</summary>
    public void Stop()
    {
        _motion.Stop();
        Place(Vector3.Zero);
    }

    /// <summary>Takes its entities out of the world.</summary>
    public void Remove()
    {
        foreach (Entity entity in Entities)
            entity.Destroy();
    }

    private static Quaternion Heading(Vector3 movement)
    {
        float level = MathF.Sqrt(movement.X * movement.X + movement.Z * movement.Z);
        return Quaternion.CreateFromAxisAngle(Vector3.UnitY, level > 0 ? MathF.Atan2(-movement.X, -movement.Z) : 0)
               * Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.Atan2(movement.Y, level));
    }

    private sealed class Part
    {
        private readonly StaticModelComponent _model;
        private readonly StaticModelEffectDraw _draw;

        public Part(World world, string name, Guid model, Guid material)
        {
            // The game draws both sides of the faces.
            _draw = new StaticModelEffectDraw { BlendMode = RiggedMaterialBlendMode.Additive, DoubleSided = true };
            _model = new StaticModelComponent { Name = name, StaticModelAssetId = model, EffectDraw = _draw };
            _model.MaterialOverrides.Add(new MaterialSlotOverride { SlotIndex = 0, MaterialAssetId = material });
            Entity = new Entity { Name = name, RootComponent = _model, IsVisible = false };
            world.AddEntity(Entity);
        }

        public Entity Entity { get; }

        public void Show(Vector3 position, Quaternion orientation, Vector3 scale, float brightness, bool isNew)
        {
            _model.LocalPosition = position;
            _model.LocalOrientation = orientation;
            _model.LocalScale = scale;
            _draw.ColorMultiplier = new Vector3(brightness);
            if (isNew)
                _model.ResetInterpolation();
        }
    }
}
