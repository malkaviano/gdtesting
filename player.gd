extends CharacterBody2D

@export var speed: float = 90.0
@export var unarmed_frames: SpriteFrames
@export var sword_1h_frames: SpriteFrames
@export var xbow_frames: SpriteFrames
@export var sword_2h_frames: SpriteFrames

@onready var anim: AnimatedSprite2D = $AnimatedSprite2D

var facing: String = "down"
var is_attacking: bool = false
var has_weapon: bool = true


func _ready() -> void:
	anim.animation_finished.connect(_on_animation_finished)


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo:
		if event.keycode == KEY_1 and unarmed_frames != null:
			_switch_stance(false, unarmed_frames)
		elif event.keycode == KEY_2 and sword_1h_frames != null:
			_switch_stance(true, sword_1h_frames)
		elif event.keycode == KEY_3 and xbow_frames != null:
			_switch_stance(true, xbow_frames)
		elif event.keycode == KEY_4 and sword_2h_frames != null:
			_switch_stance(true, sword_2h_frames)
		elif (event.keycode == KEY_SPACE or event.keycode == KEY_J) and has_weapon and not is_attacking:
			_start_attack()
	elif event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		if has_weapon and not is_attacking:
			_start_attack()


func _switch_stance(armed: bool, frames: SpriteFrames) -> void:
	has_weapon = armed
	is_attacking = false
	anim.sprite_frames = frames
	anim.play("idle_" + facing)


func _start_attack() -> void:
	is_attacking = true
	anim.play("attack_" + facing)


func _on_animation_finished() -> void:
	if anim.animation.begins_with("attack_"):
		is_attacking = false
		anim.play("idle_" + facing)


func _physics_process(_delta: float) -> void:
	if is_attacking:
		velocity = Vector2.ZERO
		move_and_slide()
		return

	var dir := Input.get_vector("ui_left", "ui_right", "ui_up", "ui_down")

	# Fallback para WASD sem exigir configuracao extra no InputMap
	if dir == Vector2.ZERO:
		var wasd := Vector2(
			float(Input.is_key_pressed(KEY_D)) - float(Input.is_key_pressed(KEY_A)),
			float(Input.is_key_pressed(KEY_S)) - float(Input.is_key_pressed(KEY_W))
		)
		dir = wasd.normalized()

	velocity = dir * speed
	move_and_slide()

	if dir != Vector2.ZERO:
		if absf(dir.x) > absf(dir.y):
			facing = "right" if dir.x > 0.0 else "left"
		else:
			facing = "down" if dir.y > 0.0 else "up"
		anim.play("walk_" + facing)
	else:
		anim.play("idle_" + facing)
