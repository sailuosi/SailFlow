import { ref } from 'vue';

const visible = ref(false);
const openSeq = ref(0);

export function useOaSkinPickerState() {
  return { visible, openSeq };
}

export function openOaSkinPicker() {
  openSeq.value += 1;
  visible.value = true;
}
