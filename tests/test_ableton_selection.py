import importlib.util
import pathlib
import sys
import types
import unittest
from unittest.mock import Mock

folder = pathlib.Path(__file__).parents[1] / "integrations/ableton/Deluxe_Mikro_Manager"
package = types.ModuleType("selection_tests")
package.__path__ = [str(folder)]
sys.modules["selection_tests"] = package
spec = importlib.util.spec_from_file_location("selection_tests.selection", folder / "selection.py")
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


def note(ident, pitch, time):
    return types.SimpleNamespace(note_id=ident, pitch=pitch, start_time=time)


class Clip:
    is_midi_clip = True

    def __init__(self, track):
        self.canonical_parent = types.SimpleNamespace(canonical_parent=track)
        self.notes = [note(1, 36, 0.0), note(2, 38, 0.25), note(3, 36, 0.5), note(4, 36, 0.75)]
        self.selected = set()

    def get_all_notes_extended(self):
        return self.notes

    def get_selected_notes_extended(self):
        return [n for n in self.notes if n.note_id in self.selected]

    def deselect_all_notes(self):
        self.selected.clear()

    def select_notes_by_id(self, ids):
        self.selected.update(ids)


class SelectionTests(unittest.TestCase):
    def setUp(self):
        self.track = object()
        self.clip = Clip(self.track)
        self.song = types.SimpleNamespace(view=types.SimpleNamespace(selected_track=self.track, detail_clip=self.clip))
        self.visible = True
        self.selection = module.NoteSelection(self.song, lambda: self.visible)

    def test_masks_follow_the_latest_note_snapshot(self):
        self.selection.toggle()
        self.assertEqual(self.selection.masks(range(36, 40)), (5, 0))
        self.clip.notes = [note(5, 37, 0.0)]
        self.selection.sync()
        self.assertEqual(self.selection.masks(range(36, 40)), (2, 0))
        self.selection.toggle()
        self.assertEqual(self.selection.masks(range(36, 40)), (0, 0))

    def test_pad_groups_toggle_without_changing_notes(self):
        self.selection.toggle()
        self.selection.pad(36)
        self.assertEqual(self.clip.selected, {1, 3, 4})
        self.selection.pad(38)
        self.assertEqual(self.clip.selected, {1, 2, 3, 4})
        self.selection.pad(36)
        self.assertEqual(self.clip.selected, {2})
        self.selection.pad(50)
        self.assertEqual(self.clip.selected, {2})
        self.assertEqual([n.pitch for n in self.clip.notes], [36, 38, 36, 36])

    def test_wheel_range_and_plain_turn_replaces_range(self):
        self.selection.toggle()
        self.selection.pad(36)
        self.selection.pad(38)
        self.selection.turn(1)
        self.assertEqual(self.clip.selected, {1})
        self.selection.turn(1, True)
        self.assertEqual(self.clip.selected, {1, 2})
        self.selection.turn(1, True)
        self.assertEqual(self.clip.selected, {1, 2, 3})
        self.selection.turn(-1, True)
        self.assertEqual(self.clip.selected, {1, 2})
        # Releasing Shift alone performs no selection operation.
        self.assertEqual(self.clip.selected, {1, 2})
        self.selection.turn(1)
        self.assertEqual(self.clip.selected, {3})
        self.selection.turn(1)
        self.selection.turn(1)
        self.assertEqual(self.clip.selected, {4})

    def test_exit_keeps_live_selection_and_track_change_exits(self):
        self.selection.toggle()
        self.selection.pad(36)
        self.selection.toggle()
        self.assertEqual(self.clip.selected, {1, 3, 4})
        self.selection.toggle()
        self.song.view.selected_track = object()
        self.selection.sync()
        self.assertFalse(self.selection.enabled)
        self.assertFalse(self.selection.available)

    def test_closed_editor_audio_and_other_clip_on_same_track(self):
        self.selection.toggle()
        self.selection.pad(36)
        second = Clip(self.track)
        self.song.view.detail_clip = second
        self.selection.sync()
        self.assertTrue(self.selection.enabled)
        self.assertEqual(self.selection.pitches, set())
        self.assertEqual(self.clip.selected, {1, 3, 4})
        self.visible = False
        self.selection.sync()
        self.assertFalse(self.selection.enabled)
        self.selection.toggle()
        self.assertFalse(self.selection.enabled)
        self.visible = True
        second.is_midi_clip = False
        self.selection.toggle()
        self.assertFalse(self.selection.enabled)

    def test_erase_deletes_only_native_selection_and_is_one_undo_step(self):
        self.song.begin_undo_step, self.song.end_undo_step = Mock(), Mock()
        self.clip.remove_notes_by_id = Mock(side_effect=lambda ids: setattr(self.clip, "notes", [n for n in self.clip.notes if n.note_id not in ids]))
        self.selection.toggle()
        self.assertFalse(self.selection.can_erase())
        self.selection.erase()
        self.clip.remove_notes_by_id.assert_not_called()
        self.selection.pad(36)
        self.selection.turn(1)
        self.assertEqual(self.clip.selected, {1})
        self.assertTrue(self.selection.can_erase())
        self.selection.erase()
        self.assertEqual([n.note_id for n in self.clip.notes], [2, 3, 4])
        self.clip.remove_notes_by_id.assert_called_once_with((1,))
        self.song.begin_undo_step.assert_called_once_with()
        self.song.end_undo_step.assert_called_once_with()
        self.selection.enabled = False
        self.selection.erase()
        self.assertEqual(self.clip.remove_notes_by_id.call_count, 1)

    def test_selection_masks_follow_pad_mapping_and_deleted_events(self):
        self.selection.toggle()
        self.selection.pad(38)
        self.assertEqual(self.selection.masks([36, 38, 40, -1]), (3, 2))
        self.clip.notes = [n for n in self.clip.notes if n.pitch != 38]
        self.selection.sync()
        self.assertEqual(self.selection.masks([36, 38, 40]), (1, 0))
        self.selection.turn(1)
        self.assertEqual(self.selection.pitches, set())


class PropertyTests(unittest.TestCase):
    class NoteVector(list):
        """Live requires its returned vector, not a newly constructed list."""

    class LiveNote(types.SimpleNamespace):
        def __setattr__(self, name, value):
            if name == "velocity" and not 1 <= value <= 127:
                raise ValueError("Invalid note velocity {}".format(value))
            super().__setattr__(name, value)

    def setUp(self):
        import copy
        from unittest.mock import Mock
        self.track = object()
        self.clip = Clip(self.track)
        self.clip.notes = [self.LiveNote(**vars(n)) for n in self.clip.notes]
        for i, n in enumerate(self.clip.notes):
            n.velocity, n.probability, n.velocity_deviation = 70 + i * 10, 0.5, 0.0
            n.mute = False
            n.duration, n.release_velocity, n.expression = 0.5, 64, {"pressure": [0.1, 0.8]}
        self.clip.get_selected_notes_extended = lambda: self.NoteVector(copy.deepcopy([n for n in self.clip.notes if n.note_id in self.clip.selected]))
        def apply(notes):
            if not isinstance(notes, self.NoteVector):
                raise TypeError("apply_note_modifications requires native note vector")
            changed = {n.note_id: n for n in notes}
            self.clip.notes = [changed.get(n.note_id, n) for n in self.clip.notes]
        self.clip.apply_note_modifications = Mock(side_effect=apply)
        self.song = types.SimpleNamespace(view=types.SimpleNamespace(selected_track=self.track, detail_clip=self.clip), begin_undo_step=Mock(), end_undo_step=Mock())
        self.selection = module.NoteSelection(self.song, lambda: True)
        self.selection.toggle()
        self.clip.selected = {1, 2}

    def test_relative_velocity_keeps_ids_timing_expression_and_unselected_notes(self):
        import copy
        original = copy.deepcopy(self.clip.notes)
        self.selection.navigate(1)
        self.selection.property_turn(1)
        self.assertEqual([n.velocity for n in self.clip.notes], [71, 81, 90, 100])
        for before, after in zip(original, self.clip.notes):
            self.assertEqual({k: v for k, v in vars(before).items() if k != "velocity"}, {k: v for k, v in vars(after).items() if k != "velocity"})
        self.assertEqual(self.selection.property_state(), (1, 1, "VELOCITY", "71..81"))

    def test_pages_bounds_fast_chance_and_signed_deviation(self):
        self.selection.navigate(2)
        self.selection.property_turn(1, True)
        self.assertAlmostEqual(self.clip.notes[0].probability, 0.55)
        self.selection.property_turn(1000)
        self.assertEqual(self.clip.notes[0].probability, 1)
        self.selection.navigate(1)
        self.selection.property_turn(-1, True)
        self.assertEqual(self.clip.notes[0].velocity_deviation, -5)
        self.selection.property_reset()
        self.assertEqual(self.clip.notes[0].velocity_deviation, 0)
        self.selection.navigate(99)
        self.assertEqual(self.selection.page, 5)
        self.selection.navigate(-99)
        self.assertEqual(self.selection.page, 0)

    def test_length_changes_existing_durations_and_active_sets_group_state(self):
        self.clip.notes[1].duration = 1.0
        self.selection.navigate(4)
        self.selection.property_turn(1)
        self.assertEqual([n.duration for n in self.clip.notes[:2]], [0.5625, 1.0625])
        self.assertIn("BEATS", self.selection.property_state()[3])
        self.selection.property_reset()
        self.assertEqual([n.duration for n in self.clip.notes[:2]], [0.25, 0.25])
        self.selection.navigate(1)
        self.selection.property_turn(-1)
        self.assertEqual(self.selection.property_state()[3], "OFF")
        self.assertTrue(all(n.mute is True for n in self.clip.notes[:2]))
        self.clip.notes[1].mute = False
        self.assertEqual(self.selection.property_state()[3], "MIXED")
        self.selection.property_turn(1)
        self.assertTrue(all(n.mute is False for n in self.clip.notes[:2]))
        self.selection.property_turn(-1)
        self.selection.property_reset()
        self.assertEqual(self.selection.property_state()[3], "ON")

    def test_copy_paste_properties_preserves_target_identity_and_expression(self):
        import copy
        self.selection.navigate(1)
        self.clip.notes[0].mute = True
        self.clip.notes[1].probability = 0.25
        self.assertTrue(self.selection.copy_properties())
        self.clip.selected = {3, 4}
        before = copy.deepcopy(self.clip.notes[2:])
        self.assertTrue(self.selection.paste_properties())
        for source, old, target in zip(self.clip.notes[:2], before, self.clip.notes[2:]):
            for field in self.selection.PROPERTY_FIELDS:
                self.assertEqual(getattr(source, field), getattr(target, field))
            for field in ("pitch", "start_time", "note_id", "release_velocity", "expression"):
                self.assertEqual(getattr(old, field), getattr(target, field))
        self.song.begin_undo_step.assert_called_once()
        self.song.end_undo_step.assert_called_once()
        self.assertFalse(self.selection.paste_properties())
        self.assertEqual(self.song.begin_undo_step.call_count, 1)

    def test_clipboard_trace_reports_source_target_counts_and_actual_readback(self):
        self.selection.log = Mock()
        self.selection.navigate(1)
        self.clip.selected = {1, 2, 3, 4}
        self.selection.copy_properties()
        self.assertIn("count=4", self.selection.log.call_args.args[0])
        # Same notes, but change values so paste must write all four.
        for n in self.clip.notes:
            n.velocity = 1
        self.selection.paste_properties()
        message = self.selection.log.call_args.args[0]
        self.assertIn("sources=4; targets=4; matched=4", message)
        self.assertIn("readback=", message)
        self.assertEqual([n.velocity for n in self.clip.notes], [70, 80, 90, 100])

    def test_copy_order_counts_empty_selection_and_page_context(self):
        self.assertFalse(self.selection.copy_properties())
        self.selection.navigate(1)
        # Equal start times use pitch, not input vector order.
        self.clip.notes[0].start_time = self.clip.notes[1].start_time
        self.clip.notes.reverse()
        self.assertTrue(self.selection.copy_properties())
        self.clip.selected = {3}
        self.assertTrue(self.selection.paste_properties())
        self.assertEqual(next(n.velocity for n in self.clip.notes if n.note_id == 3), 70)
        self.clip.selected.clear()
        self.assertFalse(self.selection.copy_properties())
        self.assertFalse(self.selection.paste_properties())
        self.assertEqual(len(self.selection._property_buffer), 2)
        self.clip.selected = {1}
        self.selection.copy_properties()
        self.clip.selected = {2, 3, 4}
        untouched = [(n.note_id, n.velocity) for n in self.clip.notes if n.note_id in (3, 4)]
        self.selection.paste_properties()
        self.assertEqual(untouched, [(n.note_id, n.velocity) for n in self.clip.notes if n.note_id in (3, 4)])

    def test_property_clipboard_survives_source_deletion_and_paste_error_closes_undo(self):
        self.selection.navigate(1)
        self.selection.copy_properties()
        self.clip.notes = [n for n in self.clip.notes if n.note_id not in (1, 2)]
        self.clip.selected = {3, 4}
        self.clip.apply_note_modifications.side_effect = RuntimeError("removed note")
        with self.assertRaises(RuntimeError):
            self.selection.paste_properties()
        self.song.end_undo_step.assert_called_once()
        self.assertTrue(self.selection.enabled)

    def test_velocity_minimum_is_one_and_events_stays_editable(self):
        self.clip.selected = {1}
        self.selection.navigate(1)
        self.selection.property_turn(-1000, True)
        self.assertEqual(self.clip.notes[0].velocity, 1)
        writes = self.clip.apply_note_modifications.call_count
        self.selection.property_turn(-1)
        self.selection.property_turn(-1000, True)
        self.assertEqual(self.clip.apply_note_modifications.call_count, writes)
        self.assertTrue(self.selection.enabled)
        self.assertEqual(self.selection.page, 1)
        self.selection.property_turn(1)
        self.assertEqual(self.clip.notes[0].velocity, 2)

    def test_group_limit_keeps_differences_and_does_not_add_empty_undo(self):
        self.clip.notes[0].velocity, self.clip.notes[1].velocity = 120, 127
        self.selection.navigate(1)
        self.selection.property_turn(1)
        self.song.begin_undo_step.assert_not_called()
        self.selection.property_turn(-5)
        self.assertEqual([n.velocity for n in self.clip.notes[:2]], [115, 122])
        self.selection.property_turn(5)
        self.assertEqual([n.velocity for n in self.clip.notes[:2]], [120, 127])

    def test_no_selection_or_missing_property_never_edits_all_notes(self):
        self.selection.navigate(1)
        self.clip.selected.clear()
        self.selection.property_turn(1)
        self.assertEqual(self.selection.property_state()[3], "NO NOTES")
        self.clip.selected = {1}
        del self.clip.notes[0].velocity
        self.selection.property_reset()
        self.assertEqual(self.selection.property_state()[3], "UNAVAILABLE")
        self.clip.apply_note_modifications.assert_not_called()

    def test_undo_gesture_closes_on_timeout_selection_navigation_and_exit(self):
        from unittest.mock import patch
        self.selection.navigate(1)
        with patch.object(module.time, "monotonic", return_value=1):
            self.selection.property_turn(1)
            self.selection.property_turn(1)
            self.song.begin_undo_step.assert_called_once()
        with patch.object(module.time, "monotonic", return_value=2):
            self.selection.sync()
        self.song.end_undo_step.assert_called_once()
        self.selection.property_turn(1)
        self.clip.selected = {3}
        self.selection.sync()
        self.assertEqual(self.song.end_undo_step.call_count, 2)
        self.selection.property_turn(1)
        self.selection.turn(1)
        self.assertEqual(self.song.end_undo_step.call_count, 3)
        self.clip.selected = {1}
        self.selection.property_turn(1)
        self.selection.enabled = False
        self.assertEqual(self.song.end_undo_step.call_count, 4)

    def test_deleted_clip_and_apply_failure_close_undo(self):
        self.selection.navigate(1)
        self.selection.property_turn(1)
        self.song.view.detail_clip = None
        self.selection.sync()
        self.song.end_undo_step.assert_called_once()
        self.assertFalse(self.selection.enabled)
        self.song.view.detail_clip = self.clip
        self.selection.toggle()
        self.selection.navigate(1)
        self.clip.selected = {1}
        self.clip.apply_note_modifications.side_effect = RuntimeError("removed note")
        with self.assertRaises(RuntimeError):
            self.selection.property_turn(1)
        self.assertFalse(self.selection._undo_open)

    def test_note_clipboard_preserves_offsets_values_and_source_after_edits(self):
        from unittest.mock import patch
        self.clip.looping, self.clip.loop_start, self.clip.loop_end = True, 0.0, 8.0
        self.clip.selected = {1, 3}
        original = [(n.pitch, n.start_time, n.duration) for n in self.clip.notes]

        def add(specifications):
            next_id = max(n.note_id for n in self.clip.notes) + 1
            self.clip.notes.extend(self.LiveNote(note_id=next_id + i, **vars(spec))
                                   for i, spec in enumerate(specifications))

        self.clip.add_new_notes = Mock(side_effect=add)
        fake_clip = types.ModuleType("Live.Clip")
        fake_clip.MidiNoteSpecification = types.SimpleNamespace
        with patch.object(module, "grid_step", return_value=0.25), patch.dict(sys.modules, {"Live.Clip": fake_clip}):
            self.assertTrue(self.selection.copy_notes())
            self.clip.notes[0].velocity = 5
            self.selection.insertion_turn(4)
            self.assertEqual(self.selection.insertion_position, 2.0)
            self.assertTrue(self.selection.paste_notes())
            inserted = self.clip.get_selected_notes_extended()
            self.assertEqual([(n.pitch, n.start_time) for n in inserted], [(36, 2.0), (36, 2.5)])
            self.assertEqual([n.velocity for n in inserted], [70, 90])
            self.assertEqual([n.probability for n in inserted], [0.5, 0.5])
            self.assertEqual([n.release_velocity for n in inserted], [64, 64])
            self.assertEqual([(n.pitch, n.start_time, n.duration) for n in self.clip.notes[:4]], original)
            self.assertEqual(self.clip.selected, {5, 6})
            self.song.begin_undo_step.assert_called_once()
            self.song.end_undo_step.assert_called_once()
            self.selection.insertion_turn(1000)
            self.assertFalse(self.selection.can_paste_notes())
            self.assertFalse(self.selection.paste_notes())
            self.clip.add_new_notes.assert_called_once()

    def test_clip_cursor_grid_bounds_signature_and_clip_change(self):
        from unittest.mock import patch
        self.clip.loop_start, self.clip.loop_end = 2.0, 6.0
        self.clip.signature_numerator, self.clip.signature_denominator = 3, 4
        self.selection.insertion_position = 2.0
        with patch.object(module, "grid_step", return_value=0.25):
            self.selection.insertion_turn(1)
            self.assertEqual(self.selection.insertion_position, 2.25)
            self.assertEqual(self.selection.insertion_label(), "1.3.2")
            self.selection.insertion_turn(1, True)
            self.assertEqual(self.selection.insertion_position, 3.25)
            self.selection.insertion_turn(-100)
            self.assertEqual(self.selection.insertion_position, 2.0)
        other = Clip(self.track)
        other.loop_start, other.loop_end = 4.0, 8.0
        self.song.view.detail_clip = other
        self.selection.sync()
        self.assertEqual(self.selection.insertion_position, 4.0)


if __name__ == "__main__":
    unittest.main()
