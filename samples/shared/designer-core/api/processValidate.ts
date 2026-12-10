export type ProcessValidateMessage = {
  Level?: string;
  level?: string;
  Message?: string;
  message?: string;
  ActivityId?: string;
  activityId?: string;
};

export type ParsedValidateResult = {
  ok: boolean;
  messages: ProcessValidateMessage[];
};
